document.addEventListener('DOMContentLoaded', function () {
  const isArabic =
    document.documentElement.dir === 'rtl' ||
    (document.documentElement.lang &&
      document.documentElement.lang.startsWith('ar'));

  async function confirmAction({ title, text, confirmText, variant }) {
    if (window.AdminUI && typeof window.AdminUI.confirm === 'function') {
      return await window.AdminUI.confirm({
        title,
        message: text,
        confirmText,
        cancelText: isArabic ? 'إلغاء' : 'Cancel',
        variant,
      });
    }

    if (typeof Swal !== 'undefined') {
      const res = await Swal.fire({
        title,
        text,
        icon: variant === 'danger' ? 'warning' : 'question',
        showCancelButton: true,
        confirmButtonColor: variant === 'danger' ? '#b91c1c' : '#1b5e42',
        cancelButtonColor: '#6b7280',
        confirmButtonText: confirmText,
        cancelButtonText: isArabic ? 'إلغاء' : 'Cancel',
      });
      return Boolean(res.isConfirmed);
    }

    return window.confirm(text);
  }

  // 1. Delete / Archive Confirmations
  document.querySelectorAll('[data-confirm-delete]').forEach((el) => {
    el.addEventListener('click', async function (event) {
      event.preventDefault();
      const message = this.getAttribute('data-confirm-delete');
      const form = this.closest('form');
      const url = this.getAttribute('href');

      const confirmed = await confirmAction({
        title:
          this.getAttribute('data-confirm-title') ||
          (isArabic ? 'تأكيد الحذف والأرشفة' : 'Confirm Archive & Deletion'),
        text: message,
        confirmText:
          this.getAttribute('data-confirm-btn') ||
          (isArabic ? 'نعم، أرشف السجل' : 'Yes, Archive'),
        variant: 'danger',
      });

      if (confirmed) {
        if (form) form.submit();
        else if (url) window.location.href = url;
      }
    });
  });

  // 2. Restore Confirmations
  document.querySelectorAll('[data-confirm-restore]').forEach((el) => {
    el.addEventListener('click', async function (event) {
      event.preventDefault();
      const message = this.getAttribute('data-confirm-restore');
      const form = this.closest('form');
      const url = this.getAttribute('href');

      const confirmed = await confirmAction({
        title:
          this.getAttribute('data-confirm-title') ||
          (isArabic ? 'تأكيد استعادة السجل' : 'Confirm Restoration'),
        text: message,
        confirmText:
          this.getAttribute('data-confirm-btn') ||
          (isArabic ? 'نعم، استعد السجل' : 'Yes, Restore'),
        variant: 'primary',
      });

      if (confirmed) {
        if (form) form.submit();
        else if (url) window.location.href = url;
      }
    });
  });
});
