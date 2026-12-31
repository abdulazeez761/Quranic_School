/* ==========================================================================
   Hafiz Public Platform — Contact & Plan Inquiry Form Controller
   Handles client-side validation, antiforgery AJAX submission to /Home/Contact,
   server error binding, confirmation UI, and mailto fallback links.
   ========================================================================== */

(function () {
  'use strict';

  const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;
  const PHONE_REGEX = /^[0-9+\-\s()]{7,25}$/;

  function getMessages(isArabic) {
    if (isArabic) {
      return {
        nameRequired: 'يرجى إدخال الاسم الكامل (حرفان على الأقل).',
        emailRequired: 'يرجى إدخال بريد إلكتروني صحيح.',
        phoneInvalid: 'يرجى إدخال رقم هاتف صحيح (أرقام فقط مع + أو -).',
        subjectRequired: 'يرجى اختيار موضوع الرسالة.',
        messageRequired: 'يرجى كتابة رسالتك (10 أحرف على الأقل).',
        networkError: 'تعذر إرسال الرسالة مؤقتاً. يرجى المحاولة مرة أخرى أو التواصل عبر البريد أو الهاتف مباشرة.',
        summaryInvalid: 'يرجى مراجعة الحقول المحددة قبل الإرسال.',
        sending: 'جارٍ الإرسال...',
      };
    }

    return {
      nameRequired: 'Please enter your full name (at least 2 characters).',
      emailRequired: 'Please enter a valid email address.',
      phoneInvalid: 'Please enter a valid phone number.',
      subjectRequired: 'Please select a subject.',
      messageRequired: 'Please write a message of at least 10 characters.',
      networkError: 'Unable to send your message right now. Please try again or reach us directly by email or phone.',
      summaryInvalid: 'Please review the highlighted fields before submitting.',
      sending: 'Sending...',
    };
  }

  function clearFieldError(form, fieldName) {
    const input = form.querySelector(`[name="${fieldName}"]`);
    const errorEl = form.querySelector(`[data-error-for="${fieldName}"]`);
    if (input) {
      input.classList.remove('is-invalid');
      input.removeAttribute('aria-invalid');
    }
    if (errorEl) {
      errorEl.textContent = '';
      errorEl.hidden = true;
    }
  }

  function setFieldError(form, fieldName, message) {
    const input = form.querySelector(`[name="${fieldName}"]`);
    const errorEl = form.querySelector(`[data-error-for="${fieldName}"]`);
    if (input) {
      input.classList.add('is-invalid');
      input.setAttribute('aria-invalid', 'true');
    }
    if (errorEl) {
      errorEl.textContent = message;
      errorEl.hidden = false;
    }
  }

  function validateForm(form, messages) {
    const errors = {};
    const name = (form.querySelector('[name="Name"]')?.value || '').trim();
    const email = (form.querySelector('[name="Email"]')?.value || '').trim();
    const phone = (form.querySelector('[name="Phone"]')?.value || '').trim();
    const subject = (form.querySelector('[name="Subject"]')?.value || '').trim();
    const message = (form.querySelector('[name="Message"]')?.value || '').trim();

    if (name.length < 2) {
      errors.Name = messages.nameRequired;
    }
    if (!EMAIL_REGEX.test(email)) {
      errors.Email = messages.emailRequired;
    }
    if (phone.length > 0 && !PHONE_REGEX.test(phone)) {
      errors.Phone = messages.phoneInvalid;
    }
    if (!subject) {
      errors.Subject = messages.subjectRequired;
    }
    if (message.length < 10) {
      errors.Message = messages.messageRequired;
    }

    ['Name', 'Email', 'Phone', 'Subject', 'Message'].forEach((field) => {
      if (errors[field]) {
        setFieldError(form, field, errors[field]);
      } else {
        clearFieldError(form, field);
      }
    });

    return errors;
  }

  function initForm(form) {
    const isArabic = document.documentElement.dir === 'rtl';
    const messages = getMessages(isArabic);
    const submitBtn = form.querySelector('[type="submit"]');
    const defaultBtnHtml = submitBtn ? submitBtn.innerHTML : '';
    const alertBox = form.querySelector('[data-form-alert]');
    const formContainer = form.closest('[data-form-shell]') || form.parentElement;
    const confirmBox = formContainer?.querySelector('[data-form-confirmation]');

    // Live error clearing on input
    ['Name', 'Email', 'Phone', 'Subject', 'Message'].forEach((fieldName) => {
      const el = form.querySelector(`[name="${fieldName}"]`);
      if (!el) return;
      const evt = el.tagName === 'SELECT' ? 'change' : 'input';
      el.addEventListener(evt, () => {
        clearFieldError(form, fieldName);
        if (alertBox) {
          alertBox.hidden = true;
        }
      });
    });

    // Reset button inside confirmation state
    if (confirmBox) {
      const resetBtn = confirmBox.querySelector('[data-reset-form]');
      if (resetBtn) {
        resetBtn.addEventListener('click', () => {
          confirmBox.hidden = true;
          form.hidden = false;
          form.reset();
          const planBanner = form.querySelector('[data-selected-plan-banner]');
          const planInput = form.querySelector('[name="Plan"]');
          if (planBanner) planBanner.classList.remove('is-visible');
          if (planInput) planInput.value = '';
          form.querySelector('[name="Name"]')?.focus();
        });
      }
    }

    form.addEventListener('submit', async (event) => {
      event.preventDefault();

      if (alertBox) {
        alertBox.hidden = true;
        alertBox.textContent = '';
      }

      const clientErrors = validateForm(form, messages);
      const errorKeys = Object.keys(clientErrors);
      if (errorKeys.length > 0) {
        if (alertBox) {
          alertBox.textContent = messages.summaryInvalid;
          alertBox.hidden = false;
        }
        form.querySelector(`[name="${errorKeys[0]}"]`)?.focus();
        return;
      }

      if (submitBtn) {
        submitBtn.disabled = true;
        submitBtn.innerHTML = `<span class="p-spinner" aria-hidden="true"></span><span>${messages.sending}</span>`;
      }

      try {
        const formData = new FormData(form);
        const token = form.querySelector('input[name="__RequestVerificationToken"]')?.value;

        const response = await fetch(form.getAttribute('action') || '/Home/Contact', {
          method: 'POST',
          body: formData,
          headers: {
            Accept: 'application/json',
            'X-Requested-With': 'XMLHttpRequest',
            ...(token ? { RequestVerificationToken: token } : {}),
          },
        });

        let payload = null;
        try {
          payload = await response.json();
        } catch {
          payload = null;
        }

        if (!response.ok || !payload?.success) {
          if (payload?.errors && typeof payload.errors === 'object') {
            Object.entries(payload.errors).forEach(([field, msg]) => {
              setFieldError(form, field, msg);
            });
          }
          if (alertBox) {
            alertBox.textContent = payload?.message || messages.networkError;
            alertBox.hidden = false;
          }
          return;
        }

        // Success UI
        if (confirmBox) {
          const refEl = confirmBox.querySelector('[data-confirm-ref]');
          const msgEl = confirmBox.querySelector('[data-confirm-text]');
          const mailtoEl = confirmBox.querySelector('[data-confirm-mailto]');

          if (refEl) refEl.textContent = payload.referenceId || '';
          if (msgEl && payload.confirmationText) {
            msgEl.textContent = payload.confirmationText;
          }
          if (mailtoEl) {
            const subjectLine = `[${payload.referenceId}] ${payload.subject || 'Hafiz Inquiry'}`;
            const bodyLines = [
              `Name: ${payload.name || ''}`,
              `Email: ${payload.email || ''}`,
              payload.plan ? `Plan: ${payload.plan}` : '',
              '',
              payload.message || '',
            ]
              .filter(Boolean)
              .join('\n');

            mailtoEl.setAttribute(
              'href',
              `mailto:${payload.recipientEmail || 'abdulazizhariri@gmail.com'}?subject=${encodeURIComponent(
                subjectLine
              )}&body=${encodeURIComponent(bodyLines)}`
            );
          }

          form.hidden = true;
          confirmBox.hidden = false;
          confirmBox.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
        }
      } catch (error) {
        console.error('Contact form submission error:', error);
        if (alertBox) {
          alertBox.textContent = messages.networkError;
          alertBox.hidden = false;
        }
      } finally {
        if (submitBtn) {
          submitBtn.disabled = false;
          submitBtn.innerHTML = defaultBtnHtml;
        }
      }
    });
  }

  function initPlanSelectors() {
    const buttons = document.querySelectorAll('[data-select-plan]');
    if (!buttons.length) return;

    const form = document.querySelector('[data-contact-form]');
    const section = document.getElementById('trial-request');
    if (!form) return;

    const planInput = form.querySelector('[name="Plan"]');
    const banner = form.querySelector('[data-selected-plan-banner]');
    const bannerName = form.querySelector('[data-selected-plan-name]');
    const clearBtn = form.querySelector('[data-clear-plan]');
    const subjectSelect = form.querySelector('[name="Subject"]');
    const messageInput = form.querySelector('[name="Message"]');
    const isArabic = document.documentElement.dir === 'rtl';

    if (clearBtn && banner && planInput) {
      clearBtn.addEventListener('click', () => {
        planInput.value = '';
        banner.classList.remove('is-visible');
      });
    }

    buttons.forEach((btn) => {
      btn.addEventListener('click', () => {
        const planTitle = btn.getAttribute('data-select-plan') || '';
        const planPrice = btn.getAttribute('data-plan-price') || '';
        const displayLabel = planPrice ? `${planTitle} (${planPrice})` : planTitle;

        if (planInput) planInput.value = displayLabel;
        if (banner && bannerName) {
          bannerName.textContent = displayLabel;
          banner.classList.add('is-visible');
        }
        if (subjectSelect && !subjectSelect.value) {
          subjectSelect.value = 'registration';
        }
        if (messageInput && !messageInput.value.trim()) {
          messageInput.value = isArabic
            ? `أرغب بالتسجيل والاستفسار عن ${displayLabel} وحجز جلسة تعريفية مجانية.`
            : `I would like to inquire about the ${displayLabel} plan and schedule a free introductory session.`;
        }

        // If previously submitted, reopen the form cleanly
        const confirmBox = form.closest('[data-form-shell]')?.querySelector('[data-form-confirmation]');
        if (confirmBox && !confirmBox.hidden) {
          confirmBox.hidden = true;
          form.hidden = false;
        }

        if (section) {
          section.scrollIntoView({ behavior: 'smooth', block: 'start' });
        }
        window.setTimeout(() => {
          form.querySelector('[name="Name"]')?.focus();
        }, 350);
      });
    });
  }

  document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('[data-contact-form]').forEach(initForm);
    initPlanSelectors();
  });
})();
