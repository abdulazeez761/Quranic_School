/* ==========================================================================
   Hafiz Stories & Showcase — Category Filtering, Live Search & Video Modal
   ========================================================================== */

(function () {
  'use strict';

  function initStoriesFilter() {
    const tabsWrap = document.querySelector('[data-stories-tabs]');
    const grid = document.querySelector('[data-stories-grid]');
    if (!tabsWrap || !grid) return;

    const tabs = Array.from(tabsWrap.querySelectorAll('[data-filter]'));
    const cards = Array.from(grid.querySelectorAll('[data-story-card]'));
    const searchInput = document.querySelector('[data-stories-search]');
    const emptyState = document.querySelector('[data-stories-empty]');
    const resetBtn = document.querySelector('[data-stories-reset]');

    let activeCategory = 'all';
    let searchQuery = '';

    // Compute initial tab counts
    const counts = { all: cards.length, student: 0, teacher: 0, parent: 0 };
    cards.forEach((card) => {
      const cat = card.getAttribute('data-category');
      if (cat && Object.prototype.hasOwnProperty.call(counts, cat)) {
        counts[cat] += 1;
      }
    });

    Object.entries(counts).forEach(([key, count]) => {
      const badge = tabsWrap.querySelector(`[data-count-for="${key}"]`);
      if (badge) badge.textContent = String(count);
    });

    const applyFilter = () => {
      const normalized = searchQuery.trim().toLowerCase();
      let visibleCount = 0;

      cards.forEach((card) => {
        const category = card.getAttribute('data-category') || '';
        const haystack = (card.getAttribute('data-search') || card.textContent || '').toLowerCase();

        const matchesCategory = activeCategory === 'all' || category === activeCategory;
        const matchesSearch = !normalized || haystack.includes(normalized);
        const visible = matchesCategory && matchesSearch;

        card.hidden = !visible;
        if (visible) visibleCount += 1;
      });

      if (emptyState) {
        emptyState.hidden = visibleCount > 0;
      }
    };

    tabs.forEach((tab) => {
      tab.addEventListener('click', () => {
        activeCategory = tab.getAttribute('data-filter') || 'all';
        tabs.forEach((t) => {
          const isCurrent = t === tab;
          t.classList.toggle('is-active', isCurrent);
          t.setAttribute('aria-selected', isCurrent ? 'true' : 'false');
        });
        applyFilter();
      });
    });

    if (searchInput) {
      searchInput.addEventListener('input', (event) => {
        searchQuery = event.target.value || '';
        applyFilter();
      });
    }

    if (resetBtn) {
      resetBtn.addEventListener('click', () => {
        activeCategory = 'all';
        searchQuery = '';
        if (searchInput) searchInput.value = '';
        tabs.forEach((t) => {
          const isAll = t.getAttribute('data-filter') === 'all';
          t.classList.toggle('is-active', isAll);
          t.setAttribute('aria-selected', isAll ? 'true' : 'false');
        });
        applyFilter();
      });
    }

    applyFilter();
  }

  function initVideoModal() {
    const modal = document.querySelector('[data-video-modal]');
    if (!modal) return;

    const titleEl = modal.querySelector('[data-video-modal-title]');
    const iframe = modal.querySelector('[data-video-modal-iframe]');
    const closeBtn = modal.querySelector('[data-video-modal-close]');
    let lastTrigger = null;

    const openModal = (youtubeId, title, triggerEl) => {
      if (!youtubeId || !iframe) return;
      lastTrigger = triggerEl;
      if (titleEl) titleEl.textContent = title || '';
      iframe.src = `https://www.youtube-nocookie.com/embed/${encodeURIComponent(youtubeId)}?autoplay=1&rel=0`;
      modal.classList.add('is-open');
      modal.setAttribute('aria-hidden', 'false');
      document.body.style.overflow = 'hidden';
      closeBtn?.focus();
    };

    const closeModal = () => {
      modal.classList.remove('is-open');
      modal.setAttribute('aria-hidden', 'true');
      document.body.style.overflow = '';
      if (iframe) iframe.src = '';
      lastTrigger?.focus();
    };

    document.querySelectorAll('[data-video-trigger]').forEach((trigger) => {
      const activate = () => {
        openModal(
          trigger.getAttribute('data-youtube-id'),
          trigger.getAttribute('data-video-title'),
          trigger
        );
      };
      trigger.addEventListener('click', activate);
      trigger.addEventListener('keydown', (event) => {
        if (event.key === 'Enter' || event.key === ' ') {
          event.preventDefault();
          activate();
        }
      });
    });

    closeBtn?.addEventListener('click', closeModal);
    modal.addEventListener('click', (event) => {
      if (event.target === modal) closeModal();
    });
    document.addEventListener('keydown', (event) => {
      if (event.key === 'Escape' && modal.classList.contains('is-open')) {
        closeModal();
      }
    });
  }

  document.addEventListener('DOMContentLoaded', () => {
    initStoriesFilter();
    initVideoModal();
  });
})();
