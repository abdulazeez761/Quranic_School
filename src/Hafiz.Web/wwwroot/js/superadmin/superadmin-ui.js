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

  function initPasswordHelpers() {
    document.querySelectorAll('[data-sa-generate-password]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const targetId = btn.getAttribute('data-sa-generate-password');
        const confirmId = btn.getAttribute('data-sa-confirm-target');
        const input = targetId ? document.getElementById(targetId) : null;
        if (!input) return;

        const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%';
        const bytes = new Uint8Array(12);
        if (window.crypto && window.crypto.getRandomValues) {
          window.crypto.getRandomValues(bytes);
        } else {
          for (let i = 0; i < bytes.length; i++) bytes[i] = Math.floor(Math.random() * 256);
        }
        let generated = 'Hfz';
        for (let i = 0; i < 9; i++) {
          generated += chars[bytes[i] % chars.length];
        }

        input.value = generated;
        input.type = 'text';
        const confirmInput = confirmId ? document.getElementById(confirmId) : null;
        if (confirmInput) {
          confirmInput.value = generated;
          confirmInput.type = 'text';
        }
        input.dispatchEvent(new Event('input', { bubbles: true }));
        if (confirmInput) confirmInput.dispatchEvent(new Event('input', { bubbles: true }));
      });
    });

    document.querySelectorAll('[data-sa-copy-target]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        const targetId = btn.getAttribute('data-sa-copy-target');
        const input = targetId ? document.getElementById(targetId) : null;
        if (!input || !input.value) return;

        try {
          await navigator.clipboard.writeText(input.value);
          const original = btn.textContent;
          const copiedLabel = btn.getAttribute('data-copied-label') || 'Copied';
          btn.textContent = copiedLabel;
          setTimeout(() => {
            btn.textContent = original;
          }, 1800);
        } catch {
          input.select();
          document.execCommand('copy');
        }
      });
    });
  }

  document.addEventListener('DOMContentLoaded', () => {
    initSidebarDrawer();
    initPasswordToggles();
    initPasswordHelpers();
  });
})();
