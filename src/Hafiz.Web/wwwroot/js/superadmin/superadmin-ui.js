/* ==========================================================================
   Hafiz SuperAdmin Portal — Shell Drawer, Password Toggle & Confirm Helpers
   ========================================================================== */

(function () {
  'use strict';

  function initSidebarDrawer() {
    const sidebar = document.getElementById('saSidebar');
    const overlay = document.getElementById('saOverlay');
    const openBtn = document.getElementById('saMenuToggle');
    const closeBtn = document.getElementById('saSidebarClose');

    if (!sidebar) return;

    const setOpen = (open) => {
      sidebar.classList.toggle('is-open', open);
      overlay?.classList.toggle('is-open', open);
      openBtn?.setAttribute('aria-expanded', open ? 'true' : 'false');
    };

    openBtn?.addEventListener('click', () => setOpen(true));
    closeBtn?.addEventListener('click', () => setOpen(false));
    overlay?.addEventListener('click', () => setOpen(false));

    document.addEventListener('keydown', (event) => {
      if (event.key === 'Escape' && sidebar.classList.contains('is-open')) {
        setOpen(false);
        openBtn?.focus();
      }
    });

    window.addEventListener('resize', () => {
      if (window.innerWidth > 992 && sidebar.classList.contains('is-open')) {
        setOpen(false);
      }
    });
  }

  function initPasswordToggles() {
    document.querySelectorAll('[data-sa-password-toggle]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const targetId = btn.getAttribute('data-sa-password-toggle');
        const input = targetId ? document.getElementById(targetId) : null;
        if (!input) return;

        const show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        btn.setAttribute('aria-pressed', show ? 'true' : 'false');

        const eyeOpen = btn.querySelector('[data-eye-open]');
        const eyeClosed = btn.querySelector('[data-eye-closed]');
        if (eyeOpen && eyeClosed) {
          eyeOpen.hidden = show;
          eyeClosed.hidden = !show;
        }
      });
    });
  }

  document.addEventListener('DOMContentLoaded', () => {
    initSidebarDrawer();
    initPasswordToggles();
  });
})();
