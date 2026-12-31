/* ==========================================================================
   Hafiz Points & Rewards — Custom Popup Modal & Form Interaction Runtime
   - Replaces native confirm() / prompt() dialogs across Admin & Student portals
   - Supports confirmation & required-reason input modals with RTL/LTR parity
   - Handles image dropzone preview + unlimited stock toggle + clipboard feedback
   ========================================================================== */
(function () {
  'use strict';

  const isRtl = () =>
    document.documentElement.dir === 'rtl' ||
    (document.documentElement.lang || '').toLowerCase().startsWith('ar');

  let activeResolve = null;
  let lastFocused = null;

  function ensureModal() {
    let backdrop = document.getElementById('ptsModalBackdrop');
    if (backdrop) return backdrop;

    const dir = isRtl() ? 'rtl' : 'ltr';
    backdrop = document.createElement('div');
    backdrop.id = 'ptsModalBackdrop';
    backdrop.className = 'pts-modal-backdrop';
    backdrop.setAttribute('role', 'dialog');
    backdrop.setAttribute('aria-modal', 'true');
    backdrop.setAttribute('aria-labelledby', 'ptsModalTitle');
    backdrop.setAttribute('dir', dir);

    backdrop.innerHTML = `
      <div class="pts-modal-dialog --primary" id="ptsModalDialog">
        <div class="pts-modal-accent"></div>
        <div class="pts-modal-header">
          <div class="pts-modal-head-main">
            <div class="pts-modal-icon" id="ptsModalIcon"><i class='bx bx-help-circle'></i></div>
            <div>
              <h3 class="pts-modal-title" id="ptsModalTitle"></h3>
              <p class="pts-modal-subtitle" id="ptsModalSubtitle" hidden></p>
            </div>
          </div>
          <button type="button" class="pts-modal-close" id="ptsModalCloseBtn" aria-label="${dir === 'rtl' ? 'إغلاق' : 'Close'}">
            <i class='bx bx-x'></i>
          </button>
        </div>
        <div class="pts-modal-body">
          <p class="pts-modal-message" id="ptsModalMessage"></p>
          <div class="pts-modal-note" id="ptsModalNote" hidden>
            <i class='bx bx-shield-quarter'></i>
            <span id="ptsModalNoteText"></span>
          </div>
          <div class="pts-modal-input-wrap" id="ptsModalInputWrap" hidden>
            <label class="pts-modal-input-label" for="ptsModalTextarea" id="ptsModalInputLabel"></label>
            <textarea class="pts-modal-textarea" id="ptsModalTextarea" rows="3" maxlength="500"></textarea>
            <div class="pts-modal-error" id="ptsModalError" hidden>
              <i class='bx bx-error-circle'></i>
              <span id="ptsModalErrorText"></span>
            </div>
          </div>
        </div>
        <div class="pts-modal-footer">
          <button type="button" class="pts-modal-btn pts-modal-btn--cancel" id="ptsModalCancelBtn"></button>
          <button type="button" class="pts-modal-btn pts-modal-btn--primary" id="ptsModalOkBtn"></button>
        </div>
      </div>
    `;

    document.body.appendChild(backdrop);

    const closeModal = (result) => {
      backdrop.classList.remove('is-open');
      document.body.style.overflow = '';
      if (lastFocused && typeof lastFocused.focus === 'function') {
        try {
          lastFocused.focus();
        } catch {
          /* ignore */
        }
      }
      lastFocused = null;
      if (activeResolve) {
        const fn = activeResolve;
        activeResolve = null;
        fn(result);
      }
    };

    backdrop.querySelector('#ptsModalCloseBtn').addEventListener('click', () => closeModal(null));
    backdrop.querySelector('#ptsModalCancelBtn').addEventListener('click', () => closeModal(null));
    backdrop.addEventListener('click', (e) => {
      if (e.target === backdrop) closeModal(null);
    });

    document.addEventListener('keydown', (e) => {
      if (!backdrop.classList.contains('is-open')) return;
      if (e.key === 'Escape') {
        e.preventDefault();
        closeModal(null);
      }
    });

    const textarea = backdrop.querySelector('#ptsModalTextarea');
    const errorWrap = backdrop.querySelector('#ptsModalError');
    textarea.addEventListener('input', () => {
      if (textarea.value.trim().length > 0) {
        textarea.classList.remove('is-error');
        errorWrap.hidden = true;
      }
    });

    backdrop.querySelector('#ptsModalOkBtn').addEventListener('click', () => {
      const inputWrap = backdrop.querySelector('#ptsModalInputWrap');
      if (!inputWrap.hidden) {
        const val = textarea.value.trim();
        const required = textarea.dataset.required !== 'false';
        if (required && val.length < 2) {
          textarea.classList.add('is-error');
          backdrop.querySelector('#ptsModalErrorText').textContent =
            textarea.dataset.errorMsg ||
            (isRtl() ? 'يرجى إدخال سبب واضح لا يقل عن حرفين.' : 'Please enter a valid reason.');
          errorWrap.hidden = false;
          textarea.focus();
          return;
        }
        closeModal({ confirmed: true, value: val });
        return;
      }
      closeModal({ confirmed: true, value: null });
    });

    return backdrop;
  }

  function openPointsModal(opts) {
    const ar = isRtl();
    const backdrop = ensureModal();
    backdrop.setAttribute('dir', ar ? 'rtl' : 'ltr');

    const dialog = backdrop.querySelector('#ptsModalDialog');
    const iconWrap = backdrop.querySelector('#ptsModalIcon');
    const titleEl = backdrop.querySelector('#ptsModalTitle');
    const subtitleEl = backdrop.querySelector('#ptsModalSubtitle');
    const messageEl = backdrop.querySelector('#ptsModalMessage');
    const noteWrap = backdrop.querySelector('#ptsModalNote');
    const noteText = backdrop.querySelector('#ptsModalNoteText');
    const inputWrap = backdrop.querySelector('#ptsModalInputWrap');
    const inputLabel = backdrop.querySelector('#ptsModalInputLabel');
    const textarea = backdrop.querySelector('#ptsModalTextarea');
    const errorWrap = backdrop.querySelector('#ptsModalError');
    const cancelBtn = backdrop.querySelector('#ptsModalCancelBtn');
    const okBtn = backdrop.querySelector('#ptsModalOkBtn');

    const variant = opts.variant || 'primary';
    dialog.className = `pts-modal-dialog --${variant}`;

    const defaultIcons = {
      primary: 'bx-check-circle',
      brass: 'bx-gift',
      warning: 'bx-error',
      danger: 'bx-trash',
    };
    const iconClass = opts.icon || defaultIcons[variant] || 'bx-help-circle';
    iconWrap.innerHTML = `<i class='bx ${iconClass}'></i>`;

    titleEl.textContent = opts.title || (ar ? 'تأكيد الإجراء' : 'Confirm Action');

    if (opts.subtitle) {
      subtitleEl.textContent = opts.subtitle;
      subtitleEl.hidden = false;
    } else {
      subtitleEl.hidden = true;
    }

    messageEl.textContent = opts.message || '';
    messageEl.hidden = !opts.message;

    if (opts.note) {
      noteText.textContent = opts.note;
      noteWrap.hidden = false;
    } else {
      noteWrap.hidden = true;
    }

    if (opts.inputLabel || opts.inputTarget) {
      inputLabel.textContent = opts.inputLabel || (ar ? 'السبب' : 'Reason');
      textarea.placeholder = opts.inputPlaceholder || '';
      textarea.value = '';
      textarea.dataset.required = opts.inputRequired === false ? 'false' : 'true';
      textarea.dataset.errorMsg = opts.inputError || '';
      textarea.classList.remove('is-error');
      errorWrap.hidden = true;
      inputWrap.hidden = false;
    } else {
      inputWrap.hidden = true;
    }

    cancelBtn.textContent = opts.cancelText || (ar ? 'إلغاء' : 'Cancel');
    okBtn.textContent = opts.okText || (ar ? 'تأكيد' : 'Confirm');
    okBtn.className = `pts-modal-btn pts-modal-btn--${variant}`;

    lastFocused = document.activeElement;
    backdrop.classList.add('is-open');
    document.body.style.overflow = 'hidden';

    setTimeout(() => {
      if (!inputWrap.hidden) textarea.focus();
      else okBtn.focus();
    }, 50);

    return new Promise((resolve) => {
      activeResolve = resolve;
    });
  }

  // Expose globally for custom views
  window.HafizPointsModal = { open: openPointsModal };

  // Declarative form submit handler: <form data-pts-modal="confirm|prompt" ...>
  document.addEventListener('submit', async function (e) {
    const form = e.target;
    if (!(form instanceof HTMLFormElement)) return;
    const mode = form.getAttribute('data-pts-modal');
    if (!mode || form.dataset.ptsModalConfirmed === '1') return;

    e.preventDefault();
    e.stopImmediatePropagation();

    const result = await openPointsModal({
      variant: form.getAttribute('data-pts-variant') || 'primary',
      icon: form.getAttribute('data-pts-icon') || '',
      title: form.getAttribute('data-pts-title') || '',
      subtitle: form.getAttribute('data-pts-subtitle') || '',
      message: form.getAttribute('data-pts-message') || '',
      note: form.getAttribute('data-pts-note') || '',
      okText: form.getAttribute('data-pts-ok') || '',
      cancelText: form.getAttribute('data-pts-cancel') || '',
      inputLabel: mode === 'prompt' ? form.getAttribute('data-pts-input-label') : null,
      inputPlaceholder: form.getAttribute('data-pts-input-placeholder') || '',
      inputTarget: form.getAttribute('data-pts-input-target') || '',
      inputError: form.getAttribute('data-pts-input-error') || '',
    });

    if (!result || !result.confirmed) return;

    const targetSelector = form.getAttribute('data-pts-input-target');
    if (targetSelector && result.value !== null) {
      const targetInput = form.querySelector(targetSelector);
      if (targetInput) targetInput.value = result.value;
    }

    form.dataset.ptsModalConfirmed = '1';
    const submitBtn = form.querySelector('button[type="submit"]');
    if (submitBtn) {
      submitBtn.disabled = true;
      submitBtn.innerHTML = `<i class='bx bx-loader-alt bx-spin'></i> ${isRtl() ? 'جارٍ التنفيذ...' : 'Processing...'}`;
    }
    form.submit();
  }, true);

  // Clipboard helper buttons: [data-pts-copy="#inputId"]
  document.addEventListener('click', async function (e) {
    const btn = e.target.closest('[data-pts-copy]');
    if (!btn) return;
    const selector = btn.getAttribute('data-pts-copy');
    const target = selector ? document.querySelector(selector) : null;
    if (!target) return;

    try {
      await navigator.clipboard.writeText(target.value || target.textContent || '');
      const originalHtml = btn.dataset.origHtml || btn.innerHTML;
      btn.dataset.origHtml = originalHtml;
      btn.innerHTML = `<i class='bx bx-check'></i> ${isRtl() ? 'تم النسخ' : 'Copied'}`;
      if (window.AdminDashboard && typeof window.AdminDashboard.showNotification === 'function') {
        window.AdminDashboard.showNotification(
          isRtl() ? 'تم نسخ رابط لوحة الصدارة بنجاح.' : 'Leaderboard link copied.',
          'success',
          2600
        );
      }
      setTimeout(() => {
        btn.innerHTML = originalHtml;
      }, 2200);
    } catch {
      target.select();
      document.execCommand('copy');
    }
  });

  // Image Dropzone enhancement + Unlimited Stock toggle sync
  function initDropzones() {
    document.querySelectorAll('[data-pts-dropzone]').forEach((zone) => {
      const input = zone.querySelector('input[type="file"]');
      const previewWrap = document.getElementById(zone.getAttribute('data-preview-target') || '');
      const previewImg = previewWrap?.querySelector('img');
      const nameEl = previewWrap?.querySelector('[data-dz-name]');
      const sizeEl = previewWrap?.querySelector('[data-dz-size]');
      const clearBtn = previewWrap?.querySelector('[data-dz-clear]');

      if (!input) return;

      const handleFile = (file) => {
        if (!file || !previewWrap || !previewImg) return;
        const reader = new FileReader();
        reader.onload = (ev) => {
          previewImg.src = ev.target.result;
          if (nameEl) nameEl.textContent = file.name;
          if (sizeEl) {
            const kb = Math.max(1, Math.round(file.size / 1024));
            sizeEl.textContent = kb >= 1024 ? `${(kb / 1024).toFixed(2)} MB` : `${kb} KB`;
          }
          previewWrap.hidden = false;
        };
        reader.readAsDataURL(file);
      };

      input.addEventListener('change', () => {
        if (input.files && input.files[0]) handleFile(input.files[0]);
      });

      ['dragenter', 'dragover'].forEach((evt) => {
        zone.addEventListener(evt, (e) => {
          e.preventDefault();
          zone.classList.add('is-dragover');
        });
      });

      ['dragleave', 'drop'].forEach((evt) => {
        zone.addEventListener(evt, (e) => {
          e.preventDefault();
          zone.classList.remove('is-dragover');
        });
      });

      zone.addEventListener('drop', (e) => {
        const files = e.dataTransfer?.files;
        if (files && files[0]) {
          try {
            const dt = new DataTransfer();
            dt.items.add(files[0]);
            input.files = dt.files;
          } catch {
            /* fallback */
          }
          handleFile(files[0]);
        }
      });

      if (clearBtn) {
        clearBtn.addEventListener('click', () => {
          input.value = '';
          const existingSrc = previewWrap.getAttribute('data-existing-src');
          if (existingSrc && previewImg) {
            previewImg.src = existingSrc;
            if (nameEl) nameEl.textContent = isRtl() ? 'الصورة الحالية للمكافأة' : 'Current reward image';
            if (sizeEl) sizeEl.textContent = '';
          } else {
            previewWrap.hidden = true;
          }
        });
      }
    });

    // Unlimited stock toggle dims stock quantity field cleanly
    const unlimitedToggle = document.getElementById('rewardUnlimitedToggle');
    const stockGroup = document.getElementById('rewardStockQuantityGroup');
    if (unlimitedToggle && stockGroup) {
      const syncStock = () => {
        stockGroup.classList.toggle('pts-field-disabled', unlimitedToggle.checked);
      };
      unlimitedToggle.addEventListener('change', syncStock);
      syncStock();
    }
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initDropzones);
  } else {
    initDropzones();
  }
})();
