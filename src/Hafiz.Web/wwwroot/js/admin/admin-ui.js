/* ==========================================================================
   Hafiz Admin Portal — Unified SaaS UX Runtime
   - Collapsible sidebar (persisted) & mobile drawer
   - Topbar popovers (Quick Create, Live Activity Notifications, Profile)
   - Command Palette (Ctrl+K / Cmd+K) with instant navigation & quick search
   - Toast notifications & AdminDashboard compatibility shim
   - Minimalist confirmation modal ([data-admin-confirm])
   - Form submission loading guards & global password visibility toggle
   - Record Grid / Table-Row view switcher & instant sorting
   ========================================================================== */

(function () {
  'use strict';

  const isArabic = () =>
    document.documentElement.dir === 'rtl' ||
    (document.documentElement.lang &&
      document.documentElement.lang.toLowerCase().startsWith('ar'));

  // ── 1. Toast Notification System ─────────────────────────────────────────
  function getToastContainer() {
    let container = document.getElementById('saasToastContainer');
    if (!container) {
      container = document.createElement('div');
      container.id = 'saasToastContainer';
      container.className = 'saas-toast-container';
      container.setAttribute('aria-live', 'polite');
      document.body.appendChild(container);
    }
    return container;
  }

  function showToast(message, type = 'info', duration = 3800) {
    if (!message) return;
    const container = getToastContainer();
    const icons = {
      success: 'bx-check-circle',
      error: 'bx-error-circle',
      danger: 'bx-error-circle',
      warning: 'bx-error',
      info: 'bx-info-circle',
    };
    const normalizedType = type === 'danger' ? 'error' : type;
    const toast = document.createElement('div');
    toast.className = `saas-toast --${normalizedType}`;
    toast.setAttribute('role', 'status');

    const iconEl = document.createElement('i');
    iconEl.className = `bx ${icons[normalizedType] || icons.info}`;

    const textEl = document.createElement('span');
    textEl.textContent = message;

    const closeBtn = document.createElement('button');
    closeBtn.type = 'button';
    closeBtn.className = 'saas-toast-close';
    closeBtn.setAttribute('aria-label', isArabic() ? 'إغلاق' : 'Close');
    closeBtn.innerHTML = "<i class='bx bx-x'></i>";
    closeBtn.addEventListener('click', () => toast.remove());

    toast.append(iconEl, textEl, closeBtn);
    container.appendChild(toast);

    if (duration > 0) {
      setTimeout(() => {
        toast.style.opacity = '0';
        toast.style.transform = 'translateY(6px)';
        toast.style.transition = 'opacity 160ms ease, transform 160ms ease';
        setTimeout(() => toast.remove(), 180);
      }, duration);
    }
  }

  function setLoadingState(button, loading) {
    if (!button) return;
    if (loading) {
      if (!button.dataset.originalHtml) {
        button.dataset.originalHtml = button.innerHTML;
      }
      button.disabled = true;
      button.classList.add('is-submitting');
      const label = isArabic() ? 'جارٍ الحفظ...' : 'Saving...';
      button.innerHTML = `<i class='bx bx-loader-alt bx-spin'></i><span>${label}</span>`;
    } else {
      button.disabled = false;
      button.classList.remove('is-submitting');
      if (button.dataset.originalHtml) {
        button.innerHTML = button.dataset.originalHtml;
      }
    }
  }

  // Global compatibility shim for legacy scripts (student/forms.js, student/search.js, etc.)
  window.AdminDashboard = window.AdminDashboard || {};
  window.AdminDashboard.showNotification = showToast;
  window.AdminDashboard.setLoadingState = setLoadingState;

  // ── 2. Minimalist Confirmation Dialog ────────────────────────────────────
  let confirmResolve = null;

  function ensureConfirmDialog() {
    let backdrop = document.getElementById('saasConfirmBackdrop');
    if (backdrop) return backdrop;

    backdrop = document.createElement('div');
    backdrop.id = 'saasConfirmBackdrop';
    backdrop.className = 'saas-confirm-backdrop';
    backdrop.setAttribute('role', 'dialog');
    backdrop.setAttribute('aria-modal', 'true');
    backdrop.innerHTML = `
      <div class="saas-confirm-dialog">
        <div class="saas-confirm-body">
          <div class="saas-confirm-icon" id="saasConfirmIcon"><i class='bx bx-error-circle'></i></div>
          <div>
            <h4 class="saas-confirm-title" id="saasConfirmTitle"></h4>
            <p class="saas-confirm-message" id="saasConfirmMessage"></p>
          </div>
        </div>
        <div class="saas-confirm-footer">
          <button type="button" class="btn btn-outline btn-sm" id="saasConfirmCancel"></button>
          <button type="button" class="btn btn-danger btn-sm" id="saasConfirmOk"></button>
        </div>
      </div>
    `;
    document.body.appendChild(backdrop);

    const close = (result) => {
      backdrop.classList.remove('is-open');
      document.body.style.overflow = '';
      if (confirmResolve) {
        const fn = confirmResolve;
        confirmResolve = null;
        fn(result);
      }
    };

    backdrop.querySelector('#saasConfirmCancel').addEventListener('click', () => close(false));
    backdrop.querySelector('#saasConfirmOk').addEventListener('click', () => close(true));
    backdrop.addEventListener('click', (e) => {
      if (e.target === backdrop) close(false);
    });
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && backdrop.classList.contains('is-open')) {
        close(false);
      }
    });

    return backdrop;
  }

  function openConfirm({
    title,
    message,
    confirmText,
    cancelText,
    variant = 'danger',
  }) {
    const ar = isArabic();
    const backdrop = ensureConfirmDialog();
    const iconBox = backdrop.querySelector('#saasConfirmIcon');
    const titleEl = backdrop.querySelector('#saasConfirmTitle');
    const msgEl = backdrop.querySelector('#saasConfirmMessage');
    const cancelBtn = backdrop.querySelector('#saasConfirmCancel');
    const okBtn = backdrop.querySelector('#saasConfirmOk');

    iconBox.className = 'saas-confirm-icon';
    okBtn.className = 'btn btn-sm';

    if (variant === 'primary') {
      iconBox.classList.add('--primary');
      iconBox.innerHTML = "<i class='bx bx-check-circle'></i>";
      okBtn.classList.add('btn-primary');
    } else if (variant === 'warning') {
      iconBox.classList.add('--warning');
      iconBox.innerHTML = "<i class='bx bx-error'></i>";
      okBtn.classList.add('btn-primary');
    } else {
      iconBox.innerHTML = "<i class='bx bx-trash'></i>";
      okBtn.classList.add('btn-danger');
    }

    titleEl.textContent = title || (ar ? 'تأكيد الإجراء' : 'Confirm action');
    msgEl.textContent = message || (ar ? 'هل أنت متأكد من المتابعة؟' : 'Are you sure you want to continue?');
    cancelBtn.textContent = cancelText || (ar ? 'إلغاء' : 'Cancel');
    okBtn.textContent = confirmText || (ar ? 'تأكيد' : 'Confirm');

    backdrop.classList.add('is-open');
    document.body.style.overflow = 'hidden';
    setTimeout(() => okBtn.focus(), 40);

    return new Promise((resolve) => {
      confirmResolve = resolve;
    });
  }

  // Declarative [data-admin-confirm] handler on buttons or forms
  document.addEventListener('click', async function (e) {
    const trigger = e.target.closest('[data-admin-confirm]');
    if (!trigger) return;
    e.preventDefault();
    const confirmed = await openConfirm({
      title: trigger.getAttribute('data-admin-confirm-title'),
      message: trigger.getAttribute('data-admin-confirm'),
      confirmText: trigger.getAttribute('data-admin-confirm-ok'),
      variant: trigger.getAttribute('data-admin-confirm-variant') || 'danger',
    });
    if (!confirmed) return;

    const form = trigger.closest('form');
    if (form) {
      form.submit();
    } else if (trigger.getAttribute('href')) {
      window.location.href = trigger.getAttribute('href');
    }
  });

  // ── 3. Sidebar Collapse (Desktop) & Mobile Drawer ────────────────────────
  function initSidebar() {
    const body = document.body;
    const collapseBtn = document.getElementById('sidebarCollapseBtn');
    const expandBtn = document.getElementById('sidebarExpandBtn');
    const mobileCloseBtn = document.getElementById('sidebarMobileClose');
    const sidebar = document.getElementById('sidebar');
    const overlay = document.getElementById('sidebarOverlay');
    const STORAGE_KEY = 'hafiz.admin.sidebarCollapsed';

    if (window.innerWidth > 1024 && localStorage.getItem(STORAGE_KEY) === '1') {
      body.classList.add('sidebar-collapsed');
    }

    function setCollapsed(collapsed) {
      body.classList.toggle('sidebar-collapsed', collapsed);
      localStorage.setItem(STORAGE_KEY, collapsed ? '1' : '0');
    }

    if (collapseBtn) {
      collapseBtn.addEventListener('click', () =>
        setCollapsed(!body.classList.contains('sidebar-collapsed'))
      );
    }
    if (expandBtn) {
      expandBtn.addEventListener('click', () => setCollapsed(false));
    }
    if (mobileCloseBtn && sidebar && overlay) {
      mobileCloseBtn.addEventListener('click', () => {
        sidebar.classList.remove('active');
        overlay.classList.remove('active');
        document.body.style.overflow = '';
      });
    }
  }

  // ── 4. Topbar Popovers, Mobile Bottom-Sheet Portal & Live Notifications ──
  function initPopovers() {
    const triggers = document.querySelectorAll('[data-popover-target]');
    const isMobileSheet = () => window.innerWidth <= 768;
    const popoverHomes = new Map();
    let lastNotifFetch = 0;
    const NOTIF_TTL_MS = 30000;

    // Sync initial bell dot state on Dashboard where today's total is already rendered
    const dashActivitySection = document.getElementById('today-activity');
    const initialDot = document.getElementById('notificationsDot');
    if (dashActivitySection && initialDot) {
      const totalToday = parseInt(
        dashActivitySection.getAttribute('data-today-activity-total') || '0',
        10
      );
      initialDot.hidden = totalToday === 0;
    }

    // Remember original wrapper parent for each popover so it restores cleanly on desktop resize
    document.querySelectorAll('.saas-popover[id]').forEach((pop) => {
      popoverHomes.set(pop.id, pop.parentElement);
    });

    let sheetBackdrop = document.getElementById('saasSheetBackdrop');
    if (!sheetBackdrop) {
      sheetBackdrop = document.createElement('div');
      sheetBackdrop.id = 'saasSheetBackdrop';
      sheetBackdrop.className = 'saas-sheet-backdrop';
      sheetBackdrop.setAttribute('aria-hidden', 'true');
      document.body.appendChild(sheetBackdrop);
    }

    function portalPopoversForViewport() {
      const mobile = isMobileSheet();
      popoverHomes.forEach((home, id) => {
        const pop = document.getElementById(id);
        if (!pop || !home) return;
        if (mobile) {
          pop.classList.add('is-mobile-sheet');
          if (pop.parentElement !== document.body) {
            document.body.appendChild(pop);
          }
        } else {
          pop.classList.remove('is-mobile-sheet');
          if (pop.parentElement !== home) {
            home.appendChild(pop);
          }
        }
      });
    }

    portalPopoversForViewport();

    function syncBackdrop() {
      const hasOpenPopover = document.querySelector('.saas-popover.is-open') !== null;
      const shouldShow = isMobileSheet() && hasOpenPopover;
      sheetBackdrop.classList.toggle('is-open', shouldShow);
      if (shouldShow) {
        document.body.style.overflow = 'hidden';
      } else if (!document.getElementById('sidebar')?.classList.contains('active')) {
        document.body.style.overflow = '';
      }
    }

    function closeAllPopovers(exceptId) {
      document.querySelectorAll('.saas-popover.is-open').forEach((pop) => {
        if (pop.id !== exceptId) {
          pop.classList.remove('is-open');
          const btn = document.querySelector(`[data-popover-target="${pop.id}"]`);
          if (btn) btn.setAttribute('aria-expanded', 'false');
        }
      });
      if (exceptId !== 'languageMenu') {
        document.getElementById('languageMenu')?.classList.remove('show');
        document.getElementById('languageToggle')?.classList.remove('active');
      }
      syncBackdrop();
    }

    sheetBackdrop.addEventListener('click', () => closeAllPopovers(null));

    triggers.forEach((btn) => {
      btn.addEventListener('click', (e) => {
        e.stopPropagation();
        portalPopoversForViewport();
        const targetId = btn.getAttribute('data-popover-target');
        const popover = document.getElementById(targetId);
        if (!popover) return;

        const willOpen = !popover.classList.contains('is-open');
        closeAllPopovers(willOpen ? targetId : null);

        if (willOpen) {
          // Force layout reflow so bottom-sheet slide-up transition plays smoothly
          void popover.offsetHeight;
        }
        popover.classList.toggle('is-open', willOpen);
        btn.setAttribute('aria-expanded', String(willOpen));
        syncBackdrop();

        if (
          willOpen &&
          targetId === 'notificationsPopover' &&
          Date.now() - lastNotifFetch > NOTIF_TTL_MS
        ) {
          lastNotifFetch = Date.now();
          loadRecentActivityNotifications();
        }
      });
    });

    const refreshBtn = document.getElementById('notificationsRefreshBtn');
    if (refreshBtn) {
      refreshBtn.addEventListener('click', (e) => {
        e.stopPropagation();
        lastNotifFetch = Date.now();
        loadRecentActivityNotifications(true);
      });
    }

    // Swipe down on any mobile bottom-sheet popover to dismiss
    document.querySelectorAll('.saas-popover').forEach((sheet) => {
      let startY = 0;
      sheet.addEventListener(
        'touchstart',
        (e) => {
          if (!isMobileSheet() || sheet.scrollTop > 0) return;
          startY = e.touches[0].clientY;
        },
        { passive: true }
      );
      sheet.addEventListener(
        'touchend',
        (e) => {
          if (!isMobileSheet() || !startY) return;
          const dy = e.changedTouches[0].clientY - startY;
          startY = 0;
          if (dy > 60) closeAllPopovers(null);
        },
        { passive: true }
      );
    });

    document.addEventListener('click', (e) => {
      if (
        !e.target.closest('.topbar-popover-wrap') &&
        !e.target.closest('.topbar-lang-wrap') &&
        !e.target.closest('.saas-popover')
      ) {
        closeAllPopovers(null);
      }
    });

    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape') {
        closeAllPopovers(null);
      }
    });

    window.addEventListener('resize', () => {
      portalPopoversForViewport();
      syncBackdrop();
    });
  }

  async function loadRecentActivityNotifications(isManualRefresh) {
    const bodyEl = document.getElementById('notificationsBody');
    const dotEl = document.getElementById('notificationsDot');
    const countEl = document.getElementById('notificationsCountBadge');
    const refreshIcon = document.querySelector('#notificationsRefreshBtn i');
    if (!bodyEl) return;

    const ar = isArabic();
    if (refreshIcon) refreshIcon.classList.add('bx-spin');

    if (!isManualRefresh || !bodyEl.querySelector('.dashboard-activity-item')) {
      bodyEl.innerHTML = `
        <div class="saas-notif-skeleton-list" aria-busy="true">
          ${[1, 2, 3]
            .map(
              () => `
            <div class="saas-notif-skeleton">
              <div class="saas-skel-box saas-skel-icon"></div>
              <div class="saas-skel-lines">
                <div class="saas-skel-box saas-skel-line" style="width: 58%;"></div>
                <div class="saas-skel-box saas-skel-line" style="width: 84%;"></div>
              </div>
            </div>`
            )
            .join('')}
        </div>`;
    }

    try {
      // Backend DashboardActivityQuery uses 0-based paging (page=0 is the first page).
      // Fetch all 4 activity categories: 0=QuranWirds, 1=Attendance, 2=Matns, 3=Sanad.
      const categories = [0, 1, 2, 3];
      const responses = await Promise.all(
        categories.map((cat) =>
          fetch(`/Admin/Home/LoadActivity?category=${cat}&page=0`, {
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            credentials: 'same-origin',
            cache: 'no-store',
          })
        )
      );

      const collected = [];
      let totalTodayAcrossCategories = 0;

      for (const res of responses) {
        if (!res.ok) continue;
        const html = await res.text();
        const tmp = document.createElement('div');
        tmp.innerHTML = html;

        const stateEl = tmp.querySelector('.dashboard-activity-state');
        if (stateEl) {
          const catTotal = parseInt(stateEl.getAttribute('data-total-today') || '0', 10);
          if (!Number.isNaN(catTotal)) totalTodayAcrossCategories += catTotal;
        }

        tmp.querySelectorAll('.dashboard-activity-item').forEach((item) => {
          const tsRaw = item.getAttribute('data-timestamp') || '';
          const tsMs = tsRaw ? Date.parse(tsRaw) : 0;
          collected.push({
            node: item.cloneNode(true),
            ts: Number.isNaN(tsMs) ? 0 : tsMs,
          });
        });
      }

      // Sort newest-first across all categories and display up to 12 recent items
      collected.sort((a, b) => b.ts - a.ts);
      const visibleItems = collected.slice(0, 12);
      const badgeTotal = Math.max(totalTodayAcrossCategories, collected.length);

      if (countEl) {
        if (badgeTotal > 0) {
          countEl.textContent = badgeTotal > 99 ? '99+' : String(badgeTotal);
          countEl.hidden = false;
        } else {
          countEl.hidden = true;
        }
      }

      if (dotEl) {
        dotEl.hidden = badgeTotal === 0;
      }

      if (visibleItems.length === 0) {
        bodyEl.innerHTML = `
          <div class="saas-notif-empty">
            <i class='bx bx-bell-off'></i>
            <div style="font-weight: 600; color: var(--s-text); margin-bottom: 2px;">${ar ? 'لا توجد أنشطة مسجلة اليوم بعد' : 'No activity recorded today yet'}</div>
            <div>${ar ? 'ستظهر هنا أحدث الأوراد والمتون والسند وتسجيلات الحضور فور حدوثها.' : 'Latest wirds, matns, sanad, and attendance logs will appear here.'}</div>
          </div>`;
      } else {
        const container = document.createElement('div');
        visibleItems.forEach(({ node }) => container.appendChild(node));
        bodyEl.innerHTML = '';
        bodyEl.appendChild(container);
      }
    } catch {
      bodyEl.innerHTML = `
        <div class="saas-notif-empty">
          <i class='bx bx-error-circle'></i>
          <div>${ar ? 'تعذر تحميل الأنشطة حالياً.' : 'Unable to load activity right now.'}</div>
        </div>`;
    } finally {
      if (refreshIcon) {
        window.setTimeout(() => refreshIcon.classList.remove('bx-spin'), 250);
      }
    }
  }

  // ── 5. Command Palette (Ctrl+K / Cmd+K) ──────────────────────────────────
  function initCommandPalette() {
    const trigger = document.getElementById('cmdPaletteTrigger');
    const backdrop = document.getElementById('cmdPaletteBackdrop');
    const input = document.getElementById('cmdPaletteInput');
    const resultsEl = document.getElementById('cmdPaletteResults');
    if (!backdrop || !input || !resultsEl) return;

    const ar = isArabic();

    // Build catalog dynamically from live sidebar links so URLs & permissions stay 100% in sync
    const navItems = [];
    document.querySelectorAll('#navigatorContainer li a[href]').forEach((a) => {
      const label = (a.querySelector('.sidebar-nav-label')?.textContent || a.textContent || '').trim();
      const icon = a.querySelector('i')?.className || 'bx bx-link';
      const href = a.getAttribute('href');
      if (label && href) {
        navItems.push({ label, icon, href, group: ar ? 'التنقل السريع' : 'Navigation' });
      }
    });

    const quickActions = [
      { label: ar ? 'إضافة طالب جديد' : 'Add New Student', icon: 'bx bx-user-plus', href: '/Admin/Students/Create', group: ar ? 'إجراءات سريعة' : 'Quick Actions' },
      { label: ar ? 'إضافة معلم جديد' : 'Add New Teacher', icon: 'bx bx-chalkboard', href: '/Admin/Teachers/Create', group: ar ? 'إجراءات سريعة' : 'Quick Actions' },
      { label: ar ? 'إضافة ولي أمر جديد' : 'Add New Parent', icon: 'bx bx-user-circle', href: '/Admin/Parents/Create', group: ar ? 'إجراءات سريعة' : 'Quick Actions' },
      { label: ar ? 'إنشاء حلقة جديدة' : 'Create New Class', icon: 'bx bx-plus-circle', href: '/Admin/Classes/Create', group: ar ? 'إجراءات سريعة' : 'Quick Actions' },
      { label: ar ? 'إضافة برنامج تعليمي' : 'Add Study Program', icon: 'bx bx-book-add', href: '/Admin/StudyPrograms/Create', group: ar ? 'إجراءات سريعة' : 'Quick Actions' },
      { label: ar ? 'إضافة متن علمي' : 'Add Scientific Matn', icon: 'bx bx-library', href: '/Admin/Matns/Create', group: ar ? 'إجراءات سريعة' : 'Quick Actions' },
    ];

    let activeIndex = 0;

    function render(query) {
      const q = (query || '').trim().toLowerCase();
      resultsEl.innerHTML = '';

      const matches = [];

      // If user typed a search term, offer direct search jumps across core directories
      if (q.length >= 2) {
        const encoded = encodeURIComponent(query.trim());
        matches.push(
          { label: ar ? `بحث في الطلاب عن "${query.trim()}"` : `Search Students for "${query.trim()}"`, icon: 'bx bx-search', href: `/Admin/Students?search=${encoded}`, group: ar ? 'بحث مباشر' : 'Search Directory' },
          { label: ar ? `بحث في المعلمين عن "${query.trim()}"` : `Search Teachers for "${query.trim()}"`, icon: 'bx bx-search', href: `/Admin/Teachers?search=${encoded}`, group: ar ? 'بحث مباشر' : 'Search Directory' },
          { label: ar ? `بحث في الحلقات عن "${query.trim()}"` : `Search Classes for "${query.trim()}"`, icon: 'bx bx-search', href: `/Admin/Classes?search=${encoded}`, group: ar ? 'بحث مباشر' : 'Search Directory' },
          { label: ar ? `بحث في أولياء الأمور عن "${query.trim()}"` : `Search Parents for "${query.trim()}"`, icon: 'bx bx-search', href: `/Admin/Parents?search=${encoded}`, group: ar ? 'بحث مباشر' : 'Search Directory' }
        );
      }

      const allItems = [...quickActions, ...navItems];
      allItems.forEach((item) => {
        if (!q || item.label.toLowerCase().includes(q) || item.href.toLowerCase().includes(q)) {
          matches.push(item);
        }
      });

      if (matches.length === 0) {
        resultsEl.innerHTML = `<div class="saas-notif-empty"><i class='bx bx-search'></i><div>${ar ? 'لا توجد نتائج مطابقة' : 'No matching commands'}</div></div>`;
        return;
      }

      let lastGroup = null;
      matches.slice(0, 14).forEach((item, idx) => {
        if (item.group !== lastGroup) {
          lastGroup = item.group;
          const lbl = document.createElement('div');
          lbl.className = 'cmd-group-label';
          lbl.textContent = item.group;
          resultsEl.appendChild(lbl);
        }

        const a = document.createElement('a');
        a.className = 'cmd-item' + (idx === 0 ? ' is-selected' : '');
        a.href = item.href;
        a.dataset.cmdIndex = String(idx);
        a.innerHTML = `
          <span class="cmd-item-main">
            <i class='${item.icon}'></i>
            <span></span>
          </span>
          <span class="cmd-item-hint">↵</span>
        `;
        a.querySelector('.cmd-item-main span').textContent = item.label;
        resultsEl.appendChild(a);
      });

      activeIndex = 0;
    }

    function updateSelection(nextIndex) {
      const items = resultsEl.querySelectorAll('.cmd-item');
      if (!items.length) return;
      activeIndex = (nextIndex + items.length) % items.length;
      items.forEach((el, idx) => {
        el.classList.toggle('is-selected', idx === activeIndex);
        if (idx === activeIndex) {
          el.scrollIntoView({ block: 'nearest' });
        }
      });
    }

    function openPalette() {
      backdrop.classList.add('is-open');
      document.body.style.overflow = 'hidden';
      input.value = '';
      render('');
      setTimeout(() => input.focus(), 30);
    }

    function closePalette() {
      backdrop.classList.remove('is-open');
      document.body.style.overflow = '';
    }

    if (trigger) trigger.addEventListener('click', openPalette);
    backdrop.addEventListener('click', (e) => {
      if (e.target === backdrop) closePalette();
    });

    input.addEventListener('input', () => render(input.value));
    input.addEventListener('keydown', (e) => {
      if (e.key === 'ArrowDown') {
        e.preventDefault();
        updateSelection(activeIndex + 1);
      } else if (e.key === 'ArrowUp') {
        e.preventDefault();
        updateSelection(activeIndex - 1);
      } else if (e.key === 'Enter') {
        const selected = resultsEl.querySelector('.cmd-item.is-selected');
        if (selected) {
          e.preventDefault();
          window.location.href = selected.getAttribute('href');
        }
      } else if (e.key === 'Escape') {
        closePalette();
      }
    });

    document.addEventListener('keydown', (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        if (backdrop.classList.contains('is-open')) closePalette();
        else openPalette();
      }
    });
  }

  // ── 6. Global Password Toggle Fallback (Fixes Teachers/Create & Edit) ────
  if (typeof window.togglePassword !== 'function') {
    window.togglePassword = function (inputId, button) {
      const input = document.getElementById(inputId);
      if (!input) return;
      const icon = button?.querySelector('i');
      if (input.type === 'password') {
        input.type = 'text';
        if (icon) icon.className = 'bx bx-hide';
      } else {
        input.type = 'password';
        if (icon) icon.className = 'bx bx-show';
      }
    };
  }

  // ── 7. Safe Form Double-Submit Guard & Dismissible Alerts ────────────────
  function initFormGuards() {
    document.querySelectorAll('form[method="post"]').forEach((form) => {
      if (
        form.classList.contains('delete-form') ||
        form.classList.contains('restore-form') ||
        form.hasAttribute('data-admin-confirm') ||
        form.hasAttribute('data-admin-no-guard')
      ) {
        return;
      }
      form.addEventListener('submit', function (e) {
        if (e.defaultPrevented) return;
        // Respect jQuery Validate if active on the form
        if (window.jQuery && window.jQuery.fn && window.jQuery.fn.valid) {
          try {
            if (!window.jQuery(form).valid()) return;
          } catch {
            /* ignore */
          }
        }
        const submitBtn = form.querySelector('button[type="submit"]:not([data-no-loading])');
        if (submitBtn && !submitBtn.disabled) {
          setTimeout(() => {
            if (!e.defaultPrevented) setLoadingState(submitBtn, true);
          }, 0);
        }
      });
    });

    // Add dismiss buttons to server-rendered TempData alerts
    document.querySelectorAll('.main-content > .alert, .settings-container > .alert, .prog-page > .alert, .matn-page > .alert, .cert-admin-page > .alert, .pts-page > .alert').forEach((alertEl) => {
      if (alertEl.querySelector('.alert-dismiss-btn, .btn-close')) return;
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'alert-dismiss-btn';
      btn.setAttribute('aria-label', isArabic() ? 'إغلاق' : 'Dismiss');
      btn.innerHTML = "<i class='bx bx-x'></i>";
      btn.addEventListener('click', () => alertEl.remove());
      alertEl.appendChild(btn);
    });
  }

  // ── 8. Record Grid View Switcher (Grid <-> List Table) & Quick Sort ──────
  function initRecordListEnhancements() {
    const grids = document.querySelectorAll('.record-grid[id]');
    if (!grids.length) return;

    const ar = isArabic();
    const VIEW_KEY = 'hafiz.admin.listViewMode';
    const savedMode = localStorage.getItem(VIEW_KEY) || 'grid';

    grids.forEach((grid) => {
      const container = grid.closest('.table-container');
      const toolbar = container?.querySelector('.table-toolbar');
      if (!toolbar) return;

      // Apply saved view mode
      if (savedMode === 'list') {
        grid.classList.add('is-list-view');
      }

      const filtersEl = toolbar.querySelector('.table-filters') || toolbar;
      if (filtersEl.querySelector('.view-mode-switcher')) return;

      // Sort dropdown
      const sortSelect = document.createElement('select');
      sortSelect.className = 'form-select form-input-sm record-sort-select';
      sortSelect.setAttribute('aria-label', ar ? 'ترتيب النتائج' : 'Sort records');
      sortSelect.innerHTML = `
        <option value="">${ar ? 'الترتيب الافتراضي' : 'Default order'}</option>
        <option value="name-asc">${ar ? 'الاسم (أ - ي)' : 'Name (A - Z)'}</option>
        <option value="name-desc">${ar ? 'الاسم (ي - أ)' : 'Name (Z - A)'}</option>
      `;

      const originalCards = Array.from(grid.querySelectorAll(':scope > .record-card'));
      sortSelect.addEventListener('change', () => {
        const mode = sortSelect.value;
        const cards = Array.from(grid.querySelectorAll(':scope > .record-card'));
        let sorted;
        if (!mode) {
          sorted = originalCards.filter((c) => grid.contains(c));
        } else {
          sorted = cards.sort((a, b) => {
            const nameA = (a.querySelector('.record-name')?.textContent || '').trim();
            const nameB = (b.querySelector('.record-name')?.textContent || '').trim();
            return mode === 'name-asc'
              ? nameA.localeCompare(nameB, ar ? 'ar' : 'en')
              : nameB.localeCompare(nameA, ar ? 'ar' : 'en');
          });
        }
        sorted.forEach((card) => grid.appendChild(card));
      });

      // Grid / List segmented toggle
      const switcher = document.createElement('div');
      switcher.className = 'view-mode-switcher';
      switcher.setAttribute('role', 'group');
      switcher.setAttribute('aria-label', ar ? 'طريقة العرض' : 'View mode');
      switcher.innerHTML = `
        <button type="button" class="view-mode-btn ${savedMode !== 'list' ? 'active' : ''}" data-view="grid" title="${ar ? 'عرض البطاقات' : 'Card view'}">
          <i class='bx bx-grid-alt'></i>
        </button>
        <button type="button" class="view-mode-btn ${savedMode === 'list' ? 'active' : ''}" data-view="list" title="${ar ? 'عرض الجدول' : 'Table view'}">
          <i class='bx bx-list-ul'></i>
        </button>
      `;

      switcher.querySelectorAll('.view-mode-btn').forEach((btn) => {
        btn.addEventListener('click', () => {
          const mode = btn.dataset.view;
          grid.classList.toggle('is-list-view', mode === 'list');
          localStorage.setItem(VIEW_KEY, mode);
          switcher.querySelectorAll('.view-mode-btn').forEach((b) =>
            b.classList.toggle('active', b.dataset.view === mode)
          );
        });
      });

      filtersEl.appendChild(sortSelect);
      filtersEl.appendChild(switcher);
    });
  }

  // ── 9. Mobile UX Enhancements (Drawer Swipe, Active Tab Centering, Bottom Nav)
  function initMobileUX() {
    const sidebar = document.getElementById('sidebar');
    const overlay = document.getElementById('sidebarOverlay');

    // Close any open popovers/sheets when opening mobile sidebar drawer
    ['sidebarToggle', 'bottomNavMenuToggle'].forEach((id) => {
      document.getElementById(id)?.addEventListener('click', () => {
        document.querySelectorAll('.saas-popover.is-open').forEach((p) => p.classList.remove('is-open'));
        document.getElementById('languageMenu')?.classList.remove('show');
        document.getElementById('languageToggle')?.classList.remove('active');
        document.getElementById('saasSheetBackdrop')?.classList.remove('is-open');
      });
    });

    // Swipe toward edge to close mobile navigation drawer
    if (sidebar && overlay) {
      let touchStartX = 0;
      let touchStartY = 0;

      sidebar.addEventListener(
        'touchstart',
        (e) => {
          if (window.innerWidth > 1024 || !sidebar.classList.contains('active')) return;
          touchStartX = e.touches[0].clientX;
          touchStartY = e.touches[0].clientY;
        },
        { passive: true }
      );

      sidebar.addEventListener(
        'touchend',
        (e) => {
          if (!touchStartX || !sidebar.classList.contains('active')) return;
          const dx = e.changedTouches[0].clientX - touchStartX;
          const dy = Math.abs(e.changedTouches[0].clientY - touchStartY);
          touchStartX = 0;
          touchStartY = 0;

          if (dy > 60) return;
          const rtl = document.documentElement.dir === 'rtl';
          const swipedToClose = rtl ? dx > 55 : dx < -55;
          if (swipedToClose) {
            sidebar.classList.remove('active');
            overlay.classList.remove('active');
            document.body.style.overflow = '';
          }
        },
        { passive: true }
      );
    }

    // Highlight "More" in mobile bottom nav when current page isn't one of the 4 quick tabs
    const bottomNav = document.querySelector('.admin-bottom-nav');
    const moreBtn = document.getElementById('bottomNavMenuToggle');
    if (bottomNav && moreBtn) {
      const hasActiveLink = bottomNav.querySelector('a.admin-bottom-nav-item.active') !== null;
      if (!hasActiveLink) {
        moreBtn.classList.add('active');
      }
    }

    // Keep active horizontal tab visible in mobile tab rails
    if (window.innerWidth <= 768) {
      document
        .querySelectorAll(
          '.archive-nav-tabs .active, .admin-student-details .tab-btn.active, .sanad-admin-tab-btn.active, .prog-filter-chip.active, .matn-cat-pill.active, .filter-tabs .active'
        )
        .forEach((activeTab) => {
          try {
            activeTab.scrollIntoView({ inline: 'center', block: 'nearest' });
          } catch {
            /* ignore older browsers */
          }
        });
    }
  }

  // ── 10. URL Search Hydration & '/' Quick-Search Shortcut ─────────────────
  function initSearchShortcuts() {
    const searchSelectors = [
      '#studentSearch',
      '#teacherSearch',
      '#parentSearch',
      '#classSearch',
      '#drClassSearch',
      '#certSearch',
      '.table-search input',
      '.matn-search-input',
      '.sanad-search-input',
      '#search',
    ];

    const findPageSearchInput = () => {
      for (const sel of searchSelectors) {
        const el = document.querySelector(sel);
        if (el && el.offsetParent !== null) return el;
      }
      return null;
    };

    // Auto-apply ?search= query parameter when arriving from the Command Palette
    try {
      const params = new URLSearchParams(window.location.search);
      const q = params.get('search');
      if (q && q.trim()) {
        const searchInput = findPageSearchInput();
        if (searchInput && !searchInput.value) {
          searchInput.value = q.trim();
          searchInput.dispatchEvent(new Event('input', { bubbles: true }));
        }
      }
    } catch {
      /* ignore */
    }

    // Pressing '/' focuses the current page's search bar (Linear/GitHub pattern)
    document.addEventListener('keydown', (e) => {
      if (e.key !== '/' || e.ctrlKey || e.metaKey || e.altKey) return;
      const tag = (e.target?.tagName || '').toLowerCase();
      if (tag === 'input' || tag === 'textarea' || tag === 'select' || e.target?.isContentEditable) {
        return;
      }
      const searchInput = findPageSearchInput();
      if (searchInput) {
        e.preventDefault();
        searchInput.focus();
        searchInput.select?.();
      } else {
        const cmdTrigger = document.getElementById('cmdPaletteTrigger');
        if (cmdTrigger) {
          e.preventDefault();
          cmdTrigger.click();
        }
      }
    });
  }

  // Expose public API
  window.AdminUI = {
    toast: showToast,
    confirm: openConfirm,
    setLoadingState,
  };

  document.addEventListener('DOMContentLoaded', function () {
    initSidebar();
    initPopovers();
    initCommandPalette();
    initFormGuards();
    initRecordListEnhancements();
    initMobileUX();
    initSearchShortcuts();
  });
})();
