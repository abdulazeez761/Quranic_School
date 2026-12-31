/* ==========================================================================
   Hafiz Auth — Login Password Visibility Toggle & Submit Loading State
   ========================================================================== */

(function () {
  'use strict';

  document.addEventListener('DOMContentLoaded', () => {
    const toggleBtn = document.querySelector('[data-password-toggle]');
    const passwordInput = document.querySelector('[data-password-input]');

    if (toggleBtn && passwordInput) {
      const eyeOpen = toggleBtn.querySelector('[data-eye-open]');
      const eyeClosed = toggleBtn.querySelector('[data-eye-closed]');

      toggleBtn.addEventListener('click', () => {
        const isCurrentlyPassword = passwordInput.type === 'password';
        passwordInput.type = isCurrentlyPassword ? 'text' : 'password';
        toggleBtn.setAttribute('aria-pressed', isCurrentlyPassword ? 'true' : 'false');
        toggleBtn.setAttribute(
          'aria-label',
          isCurrentlyPassword
            ? toggleBtn.getAttribute('data-hide-label') || 'Hide password'
            : toggleBtn.getAttribute('data-show-label') || 'Show password'
        );

        if (eyeOpen && eyeClosed) {
          eyeOpen.hidden = isCurrentlyPassword;
          eyeClosed.hidden = !isCurrentlyPassword;
        }
      });
    }

    const form = document.querySelector('[data-login-form]');
    const submitBtn = document.getElementById('loginButton');

    if (form && submitBtn) {
      form.addEventListener('submit', () => {
        // Respect jQuery Validate if loaded and form is invalid
        if (window.jQuery && typeof window.jQuery(form).valid === 'function') {
          if (!window.jQuery(form).valid()) {
            return;
          }
        }

        const loadingLabel = form.getAttribute('data-signing-in-label') || 'Signing in...';
        submitBtn.disabled = true;
        submitBtn.innerHTML = `<span class="p-spinner" aria-hidden="true"></span><span>${loadingLabel}</span>`;
      });
    }
  });
})();
