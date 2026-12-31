/* ==========================================================================
   Hafiz Points & Rewards — Real-Time Server-Sent Events (SSE) Client
   Uses browser-native EventSource (MDN SSE API) with automatic reconnection,
   burst debouncing, XSS-safe DOM updates, and clean tab-unload teardown.
   ========================================================================== */
(function () {
  'use strict';

  const root = document.querySelector('[data-pts-live]');
  if (!root || typeof window.EventSource === 'undefined') return;

  const mode = root.getAttribute('data-pts-live');
  const streamUrl = root.getAttribute('data-pts-stream-url');
  const snapshotUrl = root.getAttribute('data-pts-snapshot-url');
  if (!streamUrl) return;

  const isArabic =
    document.documentElement.dir === 'rtl' ||
    (document.documentElement.lang || '').toLowerCase().startsWith('ar');

  const pill = document.querySelector('[data-pts-live-pill]');
  const pillLabel = document.querySelector('[data-pts-live-label]');

  let source = null;
  let debounceTimer = null;
  let fetching = false;
  let pendingRefetch = false;
  let revoked = false;

  function setStatus(state, customText) {
    if (!pill) return;
    pill.classList.remove('is-connected', 'is-reconnecting', 'is-offline');
    pill.classList.add(`is-${state}`);
    if (!pillLabel) return;
    if (customText) {
      pillLabel.textContent = customText;
      return;
    }
    if (state === 'connected') {
      pillLabel.textContent = isArabic ? 'تحديث مباشر' : 'Live';
    } else if (state === 'reconnecting') {
      pillLabel.textContent = isArabic ? 'جارٍ إعادة الاتصال...' : 'Reconnecting...';
    } else {
      pillLabel.textContent = isArabic ? 'غير متصل' : 'Offline';
    }
  }

  function flash(el) {
    if (!el) return;
    el.classList.remove('pts-flash');
    void el.offsetWidth;
    el.classList.add('pts-flash');
  }

  function setTextIfChanged(selector, value) {
    const el = root.querySelector(selector);
    if (!el) return;
    const str = value == null ? '' : String(value);
    if (el.textContent !== str) {
      el.textContent = str;
      flash(el);
    }
  }

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text != null) node.textContent = String(text);
    return node;
  }

  // ── Renderers (Strictly XSS-safe using textContent) ──────────────────────

  function renderAdminDashboard(data) {
    setTextIfChanged('[data-live-field="activeSeasonName"]', data.activeSeasonName);
    if (data.activeSeasonEnd) {
      setTextIfChanged('[data-live-field="activeSeasonEnd"]', `ينتهي في ${data.activeSeasonEnd}`);
    }
    setTextIfChanged('[data-live-field="totalSeasonPoints"]', data.totalSeasonPoints);
    setTextIfChanged(
      '[data-live-field="participatingStudents"]',
      `${data.participatingStudentsCount} طالب مشارك`
    );
    setTextIfChanged('[data-live-field="totalAvailablePoints"]', data.totalAvailablePoints);
    setTextIfChanged('[data-live-field="pendingRedemptions"]', data.pendingRedemptionsCount);
    setTextIfChanged(
      '[data-live-field="rewardsAndRulesSub"]',
      `${data.activeRewardsCount} مكافأة فعّالة · ${data.activeRulesCount} قاعدة`
    );
    setTextIfChanged('[data-live-field="rulesCount"]', data.activeRulesCount);
    setTextIfChanged('[data-live-field="rewardsCount"]', data.activeRewardsCount);
    setTextIfChanged('[data-live-field="pendingTabCount"]', data.pendingRedemptionsCount);

    // Top 5 students table
    const topBody = root.querySelector('[data-live-body="topStudents"]');
    if (topBody && Array.isArray(data.topStudents)) {
      const topEmpty = root.querySelector('[data-live-empty="topStudents"]');
      const topWrap = root.querySelector('[data-live-wrap="topStudents"]');
      if (data.topStudents.length === 0) {
        if (topWrap) topWrap.hidden = true;
        if (topEmpty) topEmpty.hidden = false;
      } else {
        if (topWrap) topWrap.hidden = false;
        if (topEmpty) topEmpty.hidden = true;
        topBody.textContent = '';
        data.topStudents.forEach((s) => {
          const tr = el('tr');
          const tdRank = el('td');
          tdRank.appendChild(el('span', 'pts-badge pts-badge--brass', `#${s.rank}`));
          const tdName = el('td');
          tdName.appendChild(el('strong', '', s.displayName));
          const tdClass = el('td', 'text-muted', s.className);
          const tdPts = el('td');
          tdPts.appendChild(el('span', 'pts-delta-pos', s.seasonPoints));
          tr.append(tdRank, tdName, tdClass, tdPts);
          topBody.appendChild(tr);
        });
        flash(topBody);
      }
    }

    // Recent ledger transactions table
    const txBody = root.querySelector('[data-live-body="recentTransactions"]');
    if (txBody && Array.isArray(data.recentTransactions)) {
      const txEmpty = root.querySelector('[data-live-empty="recentTransactions"]');
      const txWrap = root.querySelector('[data-live-wrap="recentTransactions"]');
      if (data.recentTransactions.length === 0) {
        if (txWrap) txWrap.hidden = true;
        if (txEmpty) txEmpty.hidden = false;
      } else {
        if (txWrap) txWrap.hidden = false;
        if (txEmpty) txEmpty.hidden = true;
        txBody.textContent = '';
        data.recentTransactions.forEach((tx) => {
          const tr = el('tr', tx.isReversed ? 'pts-row-reversed' : '');
          const tdStu = el('td');
          tdStu.appendChild(el('strong', '', tx.studentName));
          const tdDesc = el('td');
          tdDesc.appendChild(el('div', '', tx.description));
          tdDesc.appendChild(el('small', 'text-muted', tx.categoryLabel));
          const tdPts = el('td');
          tdPts.appendChild(
            el('span', tx.points >= 0 ? 'pts-delta-pos' : 'pts-delta-neg', tx.pointsFormatted)
          );
          const tdDate = el('td', 'text-muted', tx.createdAt);
          tdDate.style.whiteSpace = 'nowrap';
          tr.append(tdStu, tdDesc, tdPts, tdDate);
          txBody.appendChild(tr);
        });
        flash(txBody);
      }
    }
  }

  function renderStudentPortal(data) {
    setTextIfChanged('[data-live-field="availablePoints"]', data.availablePoints);
    setTextIfChanged('[data-live-field="seasonPoints"]', data.seasonPoints);
    setTextIfChanged('[data-live-field="lifetimePoints"]', data.lifetimePoints);
    setTextIfChanged('[data-live-field="transactionsTotal"]', data.transactionsTotal);
    setTextIfChanged('[data-live-field="redemptionsTotal"]', data.redemptionsTotal);

    const seasonMeta = root.querySelector('[data-live-field="seasonMeta"]');
    if (seasonMeta) {
      const rankPart = data.currentSeasonRank
        ? ` · ${isArabic ? `المركز #${data.currentSeasonRank}` : `Rank #${data.currentSeasonRank}`}`
        : '';
      const nextText = `${data.activeSeasonName}${rankPart}`;
      if (seasonMeta.textContent !== nextText) {
        seasonMeta.textContent = nextText;
        flash(seasonMeta);
      }
    }

    const txBody = root.querySelector('[data-live-body="studentTransactions"]');
    if (txBody && Array.isArray(data.transactions)) {
      const txEmpty = root.querySelector('[data-live-empty="studentTransactions"]');
      const txWrap = root.querySelector('[data-live-wrap="studentTransactions"]');
      if (data.transactions.length > 0) {
        if (txWrap) txWrap.hidden = false;
        if (txEmpty) txEmpty.hidden = true;
        txBody.textContent = '';
        data.transactions.forEach((tx) => {
          const tr = el('tr', tx.isReversed ? 'pts-row-reversed' : '');
          const tdDesc = el('td');
          const strongWrap = el('div');
          strongWrap.appendChild(el('strong', '', tx.description));
          tdDesc.appendChild(strongWrap);
          if (tx.reason) tdDesc.appendChild(el('small', 'text-muted', tx.reason));

          const tdCat = el('td');
          tdCat.appendChild(el('span', 'pts-badge pts-badge--muted', tx.categoryLabel));

          const tdPts = el('td');
          tdPts.appendChild(
            el('span', tx.points >= 0 ? 'pts-delta-pos' : 'pts-delta-neg', tx.pointsFormatted)
          );

          const tdDate = el('td', 'text-muted', tx.createdAt);
          tdDate.style.whiteSpace = 'nowrap';
          tr.append(tdDesc, tdCat, tdPts, tdDate);
          txBody.appendChild(tr);
        });
        flash(txBody);
      }
    }
  }

  function renderPodium(container, entries, showAchievements) {
    if (!container) return;
    if (!Array.isArray(entries) || entries.length < 3) {
      container.hidden = true;
      return;
    }
    container.hidden = false;
    container.textContent = '';
    for (let idx = 0; idx < 3; idx++) {
      const top = entries[idx];
      const rankNum = idx + 1;
      const card = el('div', `pts-podium-card pts-podium-card--${rankNum}`);
      card.appendChild(el('div', `pts-rank-medal pts-rank-medal--${rankNum}`, rankNum));
      card.appendChild(el('div', 'pts-podium-name', top.displayName));
      if (top.className && top.className !== '-') {
        const clsEl = el('div', 'text-muted', top.className);
        clsEl.style.fontSize = '0.8rem';
        clsEl.style.marginBottom = '6px';
        card.appendChild(clsEl);
      }
      card.appendChild(el('div', 'pts-podium-score', top.seasonPoints));
      const sub = el('div', 'text-muted');
      sub.style.fontSize = '0.78rem';
      sub.textContent = isArabic ? 'نقطة' : 'points';
      if (showAchievements && top.achievementsCount > 0) {
        const achSpan = el('span');
        achSpan.textContent = ` · ★ ${top.achievementsCount}`;
        sub.appendChild(achSpan);
      }
      card.appendChild(sub);
      container.appendChild(card);
    }
    flash(container);
  }

  function renderInstituteLeaderboard(data) {
    setTextIfChanged('[data-live-field="leaderboardTotal"]', data.totalCount);

    if (data.currentStudent) {
      setTextIfChanged('[data-live-field="myRank"]', `#${data.currentStudent.rank}`);
      setTextIfChanged('[data-live-field="mySeasonPoints"]', data.currentStudent.seasonPoints);
      setTextIfChanged('[data-live-field="myEarnedCount"]', data.currentStudent.earnedCount);
    }

    const podium = root.querySelector('[data-live-body="podium"]');
    if (podium && data.page === 1) {
      renderPodium(podium, data.entries, true);
    }

    const body = root.querySelector('[data-live-body="leaderboardEntries"]');
    if (body && Array.isArray(data.entries)) {
      const wrap = root.querySelector('[data-live-wrap="leaderboardEntries"]');
      const empty = root.querySelector('[data-live-empty="leaderboardEntries"]');
      if (data.entries.length === 0) {
        if (wrap) wrap.hidden = true;
        if (empty) empty.hidden = false;
      } else {
        if (wrap) wrap.hidden = false;
        if (empty) empty.hidden = true;
        body.textContent = '';
        data.entries.forEach((row) => {
          const tr = el('tr', row.isCurrentStudent ? 'pts-row-me' : '');
          const tdRank = el('td');
          tdRank.appendChild(
            el(
              'span',
              `pts-badge ${row.rank <= 3 ? 'pts-badge--brass' : 'pts-badge--muted'}`,
              `#${row.rank}`
            )
          );

          const tdName = el('td');
          tdName.appendChild(el('strong', '', row.displayName));
          if (row.isCurrentStudent) {
            const meBadge = el('span', 'pts-badge pts-badge--success', isArabic ? 'أنت' : 'You');
            meBadge.style.marginInlineStart = '6px';
            tdName.appendChild(meBadge);
          }

          const tdClass = el('td', 'text-muted', row.className);
          const tdEarned = el('td', 'text-muted', row.earnedCount);
          const tdAch = el('td');
          if (row.achievementsCount > 0) {
            const b = el('span', 'pts-badge pts-badge--brass');
            const ic = el('i', 'bx bxs-award');
            b.append(ic, document.createTextNode(` ${row.achievementsCount}`));
            tdAch.appendChild(b);
          } else {
            tdAch.appendChild(el('span', 'text-muted', '-'));
          }

          const tdPts = el('td');
          const ptsSpan = el('span', 'pts-delta-pos', row.seasonPoints);
          ptsSpan.style.fontSize = '1.05rem';
          tdPts.appendChild(ptsSpan);

          tr.append(tdRank, tdName, tdClass, tdEarned, tdAch, tdPts);
          body.appendChild(tr);
        });
        flash(body);
      }
    }
  }

  function renderPublicLeaderboard(data) {
    const podium = root.querySelector('[data-live-body="publicPodium"]');
    renderPodium(podium, data.entries, data.showAchievements);

    const body = root.querySelector('[data-live-body="publicEntries"]');
    if (body && Array.isArray(data.entries)) {
      const wrap = root.querySelector('[data-live-wrap="publicEntries"]');
      const empty = root.querySelector('[data-live-empty="publicEntries"]');
      if (data.entries.length === 0) {
        if (wrap) wrap.hidden = true;
        if (empty) empty.hidden = false;
      } else {
        if (wrap) wrap.hidden = false;
        if (empty) empty.hidden = true;
        body.textContent = '';
        data.entries.forEach((row) => {
          const tr = el('tr');
          const tdRank = el('td');
          tdRank.appendChild(
            el(
              'span',
              `pts-badge ${row.rank <= 3 ? 'pts-badge--brass' : 'pts-badge--muted'}`,
              `#${row.rank}`
            )
          );
          const tdName = el('td');
          tdName.appendChild(el('strong', '', row.displayName));

          tr.append(tdRank, tdName);
          if (data.showAchievements) {
            const tdAch = el('td');
            if (row.achievementsCount > 0) {
              const b = el('span', 'pts-badge pts-badge--brass');
              b.append(el('i', 'bx bxs-award'), document.createTextNode(` ${row.achievementsCount}`));
              tdAch.appendChild(b);
            } else {
              tdAch.appendChild(el('span', 'text-muted', '-'));
            }
            tr.appendChild(tdAch);
          }

          const tdPts = el('td');
          const ptsSpan = el('span', 'pts-delta-pos', row.seasonPoints);
          ptsSpan.style.fontSize = '1.05rem';
          tdPts.appendChild(ptsSpan);
          tr.appendChild(tdPts);

          body.appendChild(tr);
        });
        flash(body);
      }
    }
  }

  function showRedemptionsLiveBanner() {
    const banner = root.querySelector('[data-live-banner="redemptions"]');
    if (banner) {
      banner.hidden = false;
      flash(banner);
    }
    if (window.AdminDashboard && typeof window.AdminDashboard.showNotification === 'function') {
      window.AdminDashboard.showNotification(
        isArabic
          ? 'وصل تحديث جديد على طلبات استبدال المكافآت.'
          : 'New reward redemption update received.',
        'info',
        3500
      );
    }
  }

  // ── Snapshot Fetcher with Burst Coalescing ───────────────────────────────
  async function fetchSnapshot() {
    if (!snapshotUrl) return;
    if (fetching) {
      pendingRefetch = true;
      return;
    }
    fetching = true;
    try {
      const res = await fetch(snapshotUrl, {
        credentials: 'same-origin',
        cache: 'no-store',
        headers: { Accept: 'application/json' },
      });
      if (res.status === 404 && mode === 'public-leaderboard') {
        handleRevoked();
        return;
      }
      if (!res.ok) return;
      const data = await res.json();

      if (mode === 'admin-dashboard') renderAdminDashboard(data);
      else if (mode === 'student-portal') renderStudentPortal(data);
      else if (mode === 'leaderboard') renderInstituteLeaderboard(data);
      else if (mode === 'public-leaderboard') renderPublicLeaderboard(data);
    } catch {
      // Ignore transient network errors; EventSource handles reconnection
    } finally {
      fetching = false;
      if (pendingRefetch) {
        pendingRefetch = false;
        fetchSnapshot();
      }
    }
  }

  function scheduleRefresh(eventType) {
    if (mode === 'admin-redemptions') {
      if (eventType === 'RedemptionChanged') showRedemptionsLiveBanner();
      return;
    }
    clearTimeout(debounceTimer);
    debounceTimer = setTimeout(() => {
      fetchSnapshot();
    }, 250);
  }

  function handleRevoked() {
    revoked = true;
    if (source) {
      source.close();
      source = null;
    }
    setStatus('offline', isArabic ? 'تم إيقاف الرابط العام' : 'Public link disabled');
    const notice = root.querySelector('[data-live-revoked-notice]');
    if (notice) notice.hidden = false;
  }

  // ── EventSource Connection Lifecycle ─────────────────────────────────────
  function connect() {
    if (revoked) return;
    if (source) source.close();

    source = new EventSource(streamUrl, { withCredentials: true });

    source.addEventListener('connected', () => {
      setStatus('connected');
    });

    source.onopen = () => {
      setStatus('connected');
    };

    source.addEventListener('update', (event) => {
      let type = 'PointsChanged';
      try {
        const parsed = JSON.parse(event.data || '{}');
        if (parsed.type) type = parsed.type;
      } catch {
        /* ignore */
      }
      scheduleRefresh(type);
    });

    source.addEventListener('revoked', () => {
      handleRevoked();
    });

    source.onerror = () => {
      if (revoked) return;
      if (source && source.readyState === EventSource.CLOSED) {
        setStatus('offline');
      } else {
        setStatus('reconnecting');
      }
    };
  }

  // Refresh once when tab regains visibility in case OS paused background connections
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible' && !revoked && snapshotUrl) {
      fetchSnapshot();
    }
  });

  // Cleanly release browser SSE socket when navigating away
  window.addEventListener('pagehide', () => {
    if (source) {
      source.close();
      source = null;
    }
  });

  setStatus('reconnecting', isArabic ? 'جارٍ الاتصال...' : 'Connecting...');
  connect();
})();
