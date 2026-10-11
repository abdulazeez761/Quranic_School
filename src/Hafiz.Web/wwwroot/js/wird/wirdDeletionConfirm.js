document.addEventListener('DOMContentLoaded', function () {
  document.addEventListener('submit', async function (e) {
    const formElement = e.target.closest('.delete-form');
    if (!formElement) return;

    e.preventDefault();

    const actionUrl = formElement.getAttribute('action');
    const submitBtn = formElement.querySelector('button[type="submit"]');
    const confirmMessage = submitBtn
      ? submitBtn.getAttribute('data-confirm-delete')
      : '';
    const isArabic =
      document.documentElement.lang === 'ar' ||
      document.documentElement.dir === 'rtl';

    const cardElement = formElement.closest('.wird-card');

    Swal.fire({
      title: isArabic ? 'تأكيد الحذف' : 'Confirm Deletion',
      text:
        confirmMessage ||
        (isArabic
          ? 'هل أنت متأكد من الحذف؟'
          : 'Are you sure you want to delete this?'),
      icon: 'warning',
      showCancelButton: true,
      confirmButtonColor: '#ef4444',
      cancelButtonColor: '#64748b',
      confirmButtonText: isArabic ? 'نعم، احذف!' : 'Yes, delete!',
      cancelButtonText: isArabic ? 'إلغاء' : 'Cancel',
    }).then(async (result) => {
      if (result.isConfirmed) {
        try {
          const formData = new FormData(formElement);

          const response = await fetch(actionUrl, {
            method: 'POST',
            body: formData,
          });

          if (response.ok) {
            if (cardElement) {
              const wasUnrated =
                cardElement.dataset.isUnrated === 'true' ||
                cardElement.dataset.status === 'notset';
              const wasToday = cardElement.dataset.isToday === 'true';

              cardElement.style.transition =
                'opacity 0.3s ease, transform 0.3s ease';
              cardElement.style.opacity = '0';
              cardElement.style.transform = 'scale(0.96)';
              setTimeout(() => {
                cardElement.remove();

                // Live decrement counter chips
                document
                  .querySelectorAll(
                    '.wird-tab-pill[data-filter="all"] .wird-tab-count, .wird-stat-chip.total strong, #resultsCount strong',
                  )
                  .forEach((el) => {
                    let c = parseInt(el.innerText) || 0;
                    if (c > 0) el.innerText = c - 1;
                  });
                if (wasUnrated) {
                  document
                    .querySelectorAll(
                      '.wird-tab-pill.tab-unrated .wird-tab-count, .wird-stat-chip.unrated strong',
                    )
                    .forEach((el) => {
                      let c = parseInt(el.innerText) || 0;
                      if (c > 0) el.innerText = c - 1;
                    });
                }
                if (wasToday) {
                  document
                    .querySelectorAll(
                      '.wird-tab-pill.tab-today .wird-tab-count, .wird-stat-chip.today strong',
                    )
                    .forEach((el) => {
                      let c = parseInt(el.innerText) || 0;
                      if (c > 0) el.innerText = c - 1;
                    });
                }
              }, 300);
            }

            Swal.fire({
              title: isArabic ? 'تم الحذف!' : 'Deleted!',
              text: isArabic
                ? 'تم حذف السجل بنجاح.'
                : 'Record deleted successfully.',
              icon: 'success',
              timer: 1600,
              showConfirmButton: false,
            });
          } else {
            Swal.fire({
              title: isArabic ? 'خطأ!' : 'Error!',
              text: isArabic
                ? 'حدث خطأ أثناء عملية الحذف.'
                : 'Failed to delete record.',
              icon: 'error',
            });
          }
        } catch (error) {
          console.error('Error:', error);
          Swal.fire({
            title: isArabic ? 'خطأ!' : 'Error!',
            text: isArabic
              ? 'حدثت مشكلة في الاتصال بالخادم.'
              : 'A network error occurred.',
            icon: 'error',
          });
        }
      }
    });
  });
});
