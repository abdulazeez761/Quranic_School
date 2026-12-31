/**
 * Teacher Portal - Sanad & Ijaza Page Scripts
 */

function onClassChanged(classId) {
  window.location.href = `/Teacher/Student?classId=${classId}`;
}

/**
 * Closes or hides any active modal overlays, drawers, or dialogs,
 * ensuring only one modal is active at any time, or clearing them completely when an alert opens.
 * @param {string|HTMLElement} [excludeElementOrId] - Element or ID to NOT hide
 * @returns {Array<HTMLElement>} Array of elements that were active and are now hidden
 */
function hideActiveModals(excludeElementOrId) {
  const hiddenElements = [];
  const excludeEl =
    typeof excludeElementOrId === 'string'
      ? document.getElementById(excludeElementOrId)
      : excludeElementOrId;

  // 1. All modal overlays (.modal-overlay)
  document
    .querySelectorAll(
      '.modal-overlay.active, .modal-overlay[style*="display: flex"]',
    )
    .forEach((modal) => {
      if (modal !== excludeEl) {
        modal.classList.remove('active');
        modal.style.display = 'none';
        modal.setAttribute('data-was-active-modal', 'true');
        hiddenElements.push(modal);
      }
    });

  // 2. Wird Drawer if open
  const drawer = document.getElementById('drawerPanel');
  const drawerBackdrop = document.getElementById('drawerBackdrop');
  if (
    drawer &&
    (drawer.classList.contains('active') ||
      drawer.classList.contains('is-open')) &&
    drawer !== excludeEl
  ) {
    drawer.classList.remove('active', 'is-open', 'mobile-open');
    if (drawerBackdrop) drawerBackdrop.classList.remove('active', 'is-open');
    drawer.setAttribute('data-was-active-modal', 'true');
    hiddenElements.push(drawer);
  }

  // 3. Routine Plan Modal dialog if open
  const routineDialog = document.getElementById('routineModalDialog');
  const routineBackdrop = document.getElementById('routineModalBackdrop');
  if (
    routineDialog &&
    routineDialog.classList.contains('is-open') &&
    routineDialog !== excludeEl
  ) {
    routineDialog.classList.remove('is-open');
    if (routineBackdrop) routineBackdrop.classList.remove('is-open');
    routineDialog.setAttribute('data-was-active-modal', 'true');
    hiddenElements.push(routineDialog);
  }

  // 4. Matn Modal overlay if open
  document
    .querySelectorAll('.matn-modal-overlay.show, .matn-modal-overlay.is-open')
    .forEach((matnModal) => {
      if (matnModal !== excludeEl) {
        matnModal.classList.remove('show', 'is-open');
        matnModal.setAttribute('data-was-active-modal', 'true');
        hiddenElements.push(matnModal);
      }
    });

  return hiddenElements;
}
window.hideActiveModals = hideActiveModals;

/**
 * Restores modals that were previously hidden (e.g. when an alert is dismissed or cancelled)
 * @param {Array<HTMLElement>} elements - Array returned by hideActiveModals()
 */
function restoreHiddenModals(elements) {
  if (!elements || !elements.length) return;

  elements.forEach((el) => {
    if (el.getAttribute('data-was-active-modal') === 'true') {
      el.removeAttribute('data-was-active-modal');

      if (
        el.classList.contains('modal-overlay') ||
        el.id === 'trackHistoryModal' ||
        el.id === 'startTrackModal' ||
        el.id === 'grantSanadModal'
      ) {
        el.classList.add('active');
        el.style.display = 'flex';
        document.body.style.overflow = 'hidden';
      } else if (el.id === 'drawerPanel') {
        el.classList.add('active', 'is-open', 'mobile-open');
        const drawerBackdrop = document.getElementById('drawerBackdrop');
        if (drawerBackdrop) drawerBackdrop.classList.add('active', 'is-open');
        document.body.style.overflow = 'hidden';
      } else if (el.id === 'routineModalDialog') {
        el.classList.add('is-open');
        const routineBackdrop = document.getElementById('routineModalBackdrop');
        if (routineBackdrop) routineBackdrop.classList.add('is-open');
        document.body.style.overflow = 'hidden';
      } else if (el.classList.contains('matn-modal-overlay')) {
        el.classList.add('show', 'is-open');
        document.body.style.overflow = 'hidden';
      }
    }
  });
}
window.restoreHiddenModals = restoreHiddenModals;

async function safeAlert(
  title,
  msg,
  type = 'info',
  restorePreviousModal = true,
) {
  const hiddenModals = hideActiveModals();
  let result;
  if (typeof Swal !== 'undefined') {
    result = await Swal.fire({
      title: title,
      text: msg,
      icon: type,
      confirmButtonText: 'حسناً',
      confirmButtonColor: '#2563eb',
      customClass: {
        container: 'swal2-high-zindex',
      },
    });
  } else {
    alert(title + ': ' + msg);
    result = Promise.resolve();
  }

  if (restorePreviousModal && type !== 'success') {
    restoreHiddenModals(hiddenModals);
  }

  return result;
}

function onTrackTypeChanged(val) {
  const ijazaWrapper = document.getElementById('ijazaKindWrapper');
  const modeSelect = document.getElementById('startTrackRecitationMode');
  if (val === '2') {
    // Ijaza
    if (ijazaWrapper) ijazaWrapper.style.display = 'block';
  } else {
    if (ijazaWrapper) ijazaWrapper.style.display = 'none';
    if (modeSelect) modeSelect.value = '1'; // Sanad is always FromMemory
  }
}

function onScopeChanged(val) {
  const partialRange = document.getElementById('partialScopeRange');
  if (partialRange) {
    partialRange.style.display = val === '2' ? 'flex' : 'none';
  }
}

function openStartTrackModal(studentId, studentName) {
  hideActiveModals('startTrackModal');

  const studentIdInput = document.getElementById('startTrackStudentId');
  const studentNameInput = document.getElementById('startTrackStudentName');
  const classSel = document.getElementById('classSelector');
  const classHidden = document.getElementById('startTrackClassId');
  const tag = document.getElementById('startTrackStudentTag');
  const modal = document.getElementById('startTrackModal');

  if (studentIdInput) studentIdInput.value = studentId;
  if (studentNameInput) studentNameInput.value = studentName;
  if (classHidden) {
    classHidden.value =
      classSel && classSel.value
        ? classSel.value
        : window.selectedClassId || '';
  }
  if (tag) tag.textContent = studentName || 'طالب';

  const typeSelect = document.getElementById('startTrackType');
  if (typeSelect) {
    onTrackTypeChanged(typeSelect.value);
  }

  if (modal) {
    modal.classList.add('active');
    modal.style.display = 'flex';
    document.body.style.overflow = 'hidden';
  }
}

function closeStartTrackModal() {
  const modal = document.getElementById('startTrackModal');
  if (modal) {
    modal.classList.remove('active');
    modal.style.display = 'none';
  }
  document.body.style.overflow = '';
}

async function submitStartTrack() {
  const classIdVal =
    document.getElementById('startTrackClassId')?.value ||
    document.getElementById('classSelector')?.value ||
    window.selectedClassId;
  const studentIdVal = document.getElementById('startTrackStudentId')?.value;
  const riwayaIdVal = document.getElementById('startTrackRiwayaId')?.value;

  if (!riwayaIdVal) {
    safeAlert('تنبيه', 'يرجى اختيار الرواية القرآنية أولاً', 'warning');
    return;
  }

  const trackTypeVal = parseInt(
    document.getElementById('startTrackType')?.value || '1',
    10,
  );
  const ijazaKindEl = document.getElementById('startTrackIjazaKind');
  const ijazaKindVal = parseInt(ijazaKindEl?.value || '1', 10);

  const payload = {
    StudentId: studentIdVal,
    ClassId: classIdVal,
    RiwayaId: riwayaIdVal,
    TrackType: trackTypeVal,
    RecitationMode: parseInt(
      document.getElementById('startTrackRecitationMode')?.value || '1',
      10,
    ),
    IjazaKind:
      trackTypeVal === 2 ? ijazaKindVal : ijazaKindEl ? ijazaKindVal : 1,
    Scope: parseInt(
      document.getElementById('startTrackScope')?.value || '1',
      10,
    ),
    FromJuz:
      document.getElementById('startTrackScope')?.value === '2'
        ? parseInt(document.getElementById('startTrackFromJuz')?.value, 10)
        : null,
    ToJuz:
      document.getElementById('startTrackScope')?.value === '2'
        ? parseInt(document.getElementById('startTrackToJuz')?.value, 10)
        : null,
    IntendedChainId:
      document.getElementById('startTrackIntendedChain')?.value || null,
  };

  const csrfToken =
    document.querySelector('input[name="__RequestVerificationToken"]')?.value ||
    '';

  try {
    const res = await fetch('/Teacher/Sanad/StartTrack', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        RequestVerificationToken: csrfToken,
      },
      body: JSON.stringify(payload),
    });

    let data;
    try {
      data = await res.json();
    } catch (parseErr) {
      safeAlert(
        'خطأ',
        'استجابة غير صالحة من الخادم (' + res.status + ')',
        'error',
      );
      return;
    }

    if (res.ok && data.success) {
      safeAlert(
        'تم بنجاح',
        data.message || 'تم بدء المسار بنجاح',
        'success',
      ).then(() => location.reload());
    } else {
      safeAlert(
        'تنبيه',
        data.message || 'تعذر بدء المسار، يرجى التحقق من صحة البيانات',
        'warning',
      );
    }
  } catch (e) {
    safeAlert('خطأ', 'تعذر إتمام الاتصال بالخادم: ' + e.message, 'error');
  }
}

function openGrantModal(trackId, studentName, riwayaName, riwayaId) {
  hideActiveModals('grantSanadModal');

  const trackIdInput = document.getElementById('grantTrackId');
  const studentNameInput = document.getElementById('grantStudentName');
  const riwayaNameInput = document.getElementById('grantRiwayaName');
  const tag = document.getElementById('grantStudentTag');
  const modal = document.getElementById('grantSanadModal');

  if (trackIdInput) trackIdInput.value = trackId;
  if (studentNameInput) studentNameInput.value = studentName;
  if (riwayaNameInput) riwayaNameInput.value = riwayaName || '';
  if (tag) tag.textContent = studentName || 'طالب';
  if (modal) {
    modal.classList.add('active');
    modal.style.display = 'flex';
    document.body.style.overflow = 'hidden';
  }
}

function closeGrantModal() {
  const modal = document.getElementById('grantSanadModal');
  if (modal) {
    modal.classList.remove('active');
    modal.style.display = 'none';
  }
  document.body.style.overflow = '';
}

async function submitGrantSanad() {
  const payload = {
    TrackId: document.getElementById('grantTrackId')?.value,
    SanadChainId: document.getElementById('grantSanadChainId')?.value || null,
    FinalScore: document.getElementById('grantFinalScore')?.value
      ? parseFloat(document.getElementById('grantFinalScore').value)
      : null,
    GrantPlace: document.getElementById('grantPlace')?.value?.trim() || null,
    GrantedAtHijri:
      document.getElementById('grantHijriDate')?.value?.trim() || null,
    IssueCertificate:
      document.getElementById('grantIssueCert')?.checked ?? true,
    AdminOverride:
      document.getElementById('grantAdminOverride')?.checked ?? false,
  };

  const csrfToken =
    document.querySelector('input[name="__RequestVerificationToken"]')?.value ||
    '';

  try {
    const res = await fetch('/Teacher/Sanad/Grant', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        RequestVerificationToken: csrfToken,
      },
      body: JSON.stringify(payload),
    });

    let data;
    try {
      data = await res.json();
    } catch (parseErr) {
      safeAlert(
        'خطأ',
        'استجابة غير صالحة من الخادم (' + res.status + ')',
        'error',
      );
      return;
    }

    if (res.ok && data.success) {
      safeAlert(
        'مبارك!',
        data.message || 'تم اعتماد ومنح السند بنجاح',
        'success',
      ).then(() => location.reload());
    } else {
      safeAlert('تنبيه', data.message || 'تعذر اعتماد ومنح السند', 'warning');
    }
  } catch (e) {
    safeAlert('خطأ', 'تعذر إتمام الاتصال بالخادم: ' + e.message, 'error');
  }
}

const ARABIC_SURAHS_MAP = {
  1: 'الفاتحة',
  2: 'البقرة',
  3: 'آل عمران',
  4: 'النساء',
  5: 'المائدة',
  6: 'الأنعام',
  7: 'الأعراف',
  8: 'الأنفال',
  9: 'التوبة',
  10: 'يونس',
  11: 'هود',
  12: 'يوسف',
  13: 'الرعد',
  14: 'إبراهيم',
  15: 'الحجر',
  16: 'النحل',
  17: 'الإسراء',
  18: 'الكهف',
  19: 'مريم',
  20: 'طه',
  21: 'الأنبياء',
  22: 'الحج',
  23: 'المؤمنون',
  24: 'النور',
  25: 'الفرقان',
  26: 'الشعراء',
  27: 'النمل',
  28: 'القصص',
  29: 'العنكبوت',
  30: 'الروم',
  31: 'لقمان',
  32: 'السجدة',
  33: 'الأحزاب',
  34: 'سبأ',
  35: 'فاطر',
  36: 'يس',
  37: 'الصافات',
  38: 'ص',
  39: 'الزمر',
  40: 'غافر',
  41: 'فصلت',
  42: 'الشورى',
  43: 'الزخرف',
  44: 'الدخان',
  45: 'الجاثية',
  46: 'الأحقاف',
  47: 'محمد',
  48: 'الفتح',
  49: 'الحجرات',
  50: 'ق',
  51: 'الذاريات',
  52: 'الطور',
  53: 'النجم',
  54: 'القمر',
  55: 'الرحمن',
  56: 'الواقعة',
  57: 'الحديد',
  58: 'المجادلة',
  59: 'الحشر',
  60: 'الممتحنة',
  61: 'الصف',
  62: 'الجمعة',
  63: 'المنافقون',
  64: 'التغابن',
  65: 'الطلاق',
  66: 'التحريم',
  67: 'الملك',
  68: 'القلم',
  69: 'الحاقة',
  70: 'المعارج',
  71: 'نوح',
  72: 'الجن',
  73: 'المزمل',
  74: 'المدثر',
  75: 'القيامة',
  76: 'الإنسان',
  77: 'المرسلات',
  78: 'النبأ',
  79: 'النازعات',
  80: 'عبس',
  81: 'التكوير',
  82: 'الانفطار',
  83: 'المطففين',
  84: 'الانشقاق',
  85: 'البروج',
  86: 'الطارق',
  87: 'الأعلى',
  88: 'الغاشية',
  89: 'الفجر',
  90: 'البلد',
  91: 'الشمس',
  92: 'الليل',
  93: 'الضحى',
  94: 'الشرح',
  95: 'التين',
  96: 'العلق',
  97: 'القدر',
  98: 'البينة',
  99: 'الزلزلة',
  100: 'العاديات',
  101: 'القارعة',
  102: 'التكاثر',
  103: 'العصر',
  104: 'الهمزة',
  105: 'الفيل',
  106: 'قريش',
  107: 'الماعون',
  108: 'الكوثر',
  109: 'الكافرون',
  110: 'النصر',
  111: 'المسد',
  112: 'الإخلاص',
  113: 'الفلق',
  114: 'الناس',
};

function getArabicSurahText(id, fallbackName) {
  if (fallbackName && typeof fallbackName === 'string' && fallbackName.trim().length > 0) {
    return fallbackName.trim();
  }
  if (!id) return '';
  const num = parseInt(id, 10);
  if (!isNaN(num) && ARABIC_SURAHS_MAP[num]) {
    return ARABIC_SURAHS_MAP[num];
  }
  return id;
}

/* ==========================================================================
   Student History Modal (Unified for Quran Wirds, Sanad, Matn, and Exams)
   Includes: Pagination, Multi-type tabs, Filtering by Day/Month/Range/Status
   ========================================================================== */

let historyState = {
  allRecords: [],
  filteredRecords: [],
  currentType: 'all', // 'all', 'quran', 'sanad', 'matn', 'exam'
  datePeriod: 'all', // 'all', 'today', 'month', 'day-custom', 'month-custom', 'range'
  customDay: '',
  customMonth: '',
  rangeFrom: '',
  rangeTo: '',
  statusFilter: 'all',
  currentPage: 1,
  pageSize: 6,
  trackId: null,
  studentId: null,
  studentName: '',
};

function formatHistoryDate(dateStr) {
  if (!dateStr) return { dateFormatted: '', timeFormatted: '' };
  const d = new Date(dateStr);
  if (isNaN(d.getTime())) return { dateFormatted: dateStr, timeFormatted: '' };
  const dateFormatted = d.toLocaleDateString('ar-SA', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  });
  const timeFormatted = d.toLocaleTimeString('ar-SA', {
    hour: '2-digit',
    minute: '2-digit',
  });
  return { dateFormatted, timeFormatted };
}

function getVerdictInfo(item) {
  if (item.kind === 'sanad') {
    if (item.result === 2) {
      return { badgeClass: 'verdict-warning', icon: 'bx-info-circle', text: item.resultName || 'مقبول مع ملاحظات' };
    } else if (item.result === 3) {
      return { badgeClass: 'verdict-danger', icon: 'bx-refresh', text: item.resultName || 'إعادة المقدار' };
    }
    return { badgeClass: 'verdict-pass', icon: 'bx-check-circle', text: item.resultName || 'مقبول ومتقن' };
  } else if (item.kind === 'exam') {
    if (item.passed) {
      return { badgeClass: 'verdict-pass', icon: 'bx-award', text: `اجتياز (${item.score || 0}%)` };
    }
    return { badgeClass: 'verdict-danger', icon: 'bx-refresh', text: `إعادة (${item.score || 0}%)` };
  } else {
    const statusMap = {
      5: { badgeClass: 'verdict-pass', icon: 'bx-check-circle', text: 'ممتاز' },
      4: { badgeClass: 'verdict-pass', icon: 'bx-check-circle', text: 'جيد جداً' },
      3: { badgeClass: 'verdict-pass', icon: 'bx-check', text: 'جيد' },
      2: { badgeClass: 'verdict-warning', icon: 'bx-info-circle', text: 'مقبول' },
      1: { badgeClass: 'verdict-danger', icon: 'bx-refresh', text: 'ضعيف' },
      0: { badgeClass: 'verdict-warning', icon: 'bx-time-five', text: 'لم يحدد' },
    };
    return statusMap[item.status] || { badgeClass: 'verdict-warning', icon: 'bx-time-five', text: item.statusName || 'لم يحدد' };
  }
}

async function openTrackHistoryModal(trackId, studentName, studentId) {
  hideActiveModals('trackHistoryModal');

  const container = document.getElementById('trackHistoryContent');
  const tag = document.getElementById('historyStudentTag');
  const countBadge = document.getElementById('historySessionsCountBadge');
  const modal = document.getElementById('trackHistoryModal');

  if (tag) tag.textContent = studentName || 'طالب';
  if (countBadge) countBadge.style.display = 'none';

  if (container) {
    container.innerHTML = `
      <div class="sheet-loading-state">
        <div class="sheet-skeleton-card">
          <div class="skeleton-shimmer skeleton-head"></div>
          <div class="skeleton-shimmer skeleton-journey"></div>
          <div class="skeleton-shimmer skeleton-grid"></div>
        </div>
        <div class="sheet-skeleton-card">
          <div class="skeleton-shimmer skeleton-head"></div>
          <div class="skeleton-shimmer skeleton-journey"></div>
        </div>
        <p class="sheet-loading-label"><i class='bx bx-loader-alt bx-spin'></i> جاري تحميل سجل الطالب والأوراد...</p>
      </div>`;
  }

  if (modal) {
    modal.classList.add('active');
    modal.style.display = 'flex';
    document.body.style.overflow = 'hidden';
  }

  historyState.trackId = trackId;
  historyState.studentId = studentId;
  historyState.studentName = studentName || 'طالب';
  historyState.currentPage = 1;
  historyState.currentType = 'all';
  historyState.datePeriod = 'all';
  historyState.statusFilter = 'all';
  historyState.customDay = '';
  historyState.customMonth = '';
  historyState.rangeFrom = '';
  historyState.rangeTo = '';

  try {
    let url = '/Teacher/Sanad/TrackDetails?';
    if (trackId) url += 'trackId=' + encodeURIComponent(trackId) + '&';
    if (studentId) url += 'studentId=' + encodeURIComponent(studentId);

    const res = await fetch(url);
    const data = await res.json();
    if (!data.success) {
      if (container) {
        container.innerHTML = `
          <div class="sheet-error-state">
            <div class="error-icon-circle"><i class='bx bx-error-circle'></i></div>
            <h4 class="error-title">تعذر تحميل سجل الجلسات</h4>
            <p class="error-subtitle">${data.message || 'حدث خطأ في استرجاع بيانات الجلسات من الخادم.'}</p>
            <button type="button" class="btn-sheet-retry" onclick="openTrackHistoryModal('${trackId || ''}', '${studentName || ''}', '${studentId || ''}')">
              <i class='bx bx-refresh'></i> إعادة المحاولة
            </button>
          </div>`;
      }
      return;
    }

    if (data.studentName && tag) {
      tag.textContent = data.studentName;
      historyState.studentName = data.studentName;
    }

    // Normalize and merge all types of records
    const normalized = [];

    // 1. Sanad sessions
    if (data.sessions && Array.isArray(data.sessions)) {
      data.sessions.forEach((s) => {
        normalized.push({
          ...s,
          kind: 'sanad',
          kindName: 'جلسة إسناد',
          dateObj: new Date(s.assignedDate),
          unitText: s.amountUnit === 1 ? 'آيات' : s.amountUnit === 2 ? 'أجزاء' : 'صفحات',
        });
      });
    }

    // 2. Quran wirds
    if (data.wirds && Array.isArray(data.wirds)) {
      data.wirds.forEach((w) => {
        normalized.push({
          ...w,
          kind: 'quran',
          kindName: 'ورد قرآن: ' + (w.typeName || 'تسميع'),
          dateObj: new Date(w.assignedDate),
          unitText: w.amountUnitName || (w.amountUnit === 1 ? 'صفحات' : w.amountUnit === 2 ? 'آيات' : 'أجزاء'),
        });
      });
    }

    // 3. Matn assignments
    if (data.matnAssignments && Array.isArray(data.matnAssignments)) {
      data.matnAssignments.forEach((m) => {
        normalized.push({
          ...m,
          kind: 'matn',
          kindName: 'متن علمي: ' + (m.matnTitle || 'متن'),
          dateObj: new Date(m.assignedDate),
          unitText: m.unitName || 'أبيات',
        });
      });
    }

    // 4. Sanad evaluations
    if (data.evaluations && Array.isArray(data.evaluations)) {
      data.evaluations.forEach((e) => {
        normalized.push({
          ...e,
          kind: 'exam',
          kindName: e.typeName || 'اختبار إسناد',
          dateObj: new Date(e.date),
          assignedDate: e.date,
          status: e.passed ? 1 : 5,
        });
      });
    }

    // 5. Matn progress & exams
    if (data.matnProgresses && Array.isArray(data.matnProgresses)) {
      data.matnProgresses
        .filter((p) => p.score != null || p.examDate != null)
        .forEach((p) => {
          normalized.push({
            ...p,
            kind: 'exam',
            kindName: 'اختبار متن: ' + (p.matnTitle || 'متن'),
            dateObj: new Date(p.examDate || p.createdAt),
            assignedDate: p.examDate || p.createdAt,
            passed: p.score >= 70,
            status: p.score >= 90 ? 1 : p.score >= 80 ? 2 : p.score >= 70 ? 3 : p.score >= 60 ? 4 : 5,
          });
        });
    }

    // Sort descending by date
    normalized.sort((a, b) => b.dateObj - a.dateObj);
    historyState.allRecords = normalized;

    // Render the modal interface
    initHistoryModalView();
  } catch (e) {
    if (container) {
      container.innerHTML = `
        <div class="sheet-error-state">
          <div class="error-icon-circle"><i class='bx bx-error-circle'></i></div>
          <h4 class="error-title">فشل في الاتصال</h4>
          <p class="error-subtitle">${e.message}</p>
          <button type="button" class="btn-sheet-retry" onclick="openTrackHistoryModal('${trackId || ''}', '${studentName || ''}', '${studentId || ''}')">
            <i class='bx bx-refresh'></i> إعادة المحاولة
          </button>
        </div>`;
    }
  }
}

window.openStudentHistoryModal = function (studentId, studentName) {
  openTrackHistoryModal(null, studentName, studentId);
};
window.openTrackHistoryModal = openTrackHistoryModal;

function updateTabCountBadges() {
  const records = historyState.allRecords;
  const countAll = records.length;
  const countQuran = records.filter((r) => r.kind === 'quran').length;
  const countSanad = records.filter((r) => r.kind === 'sanad').length;
  const countMatn = records.filter((r) => r.kind === 'matn').length;
  const countExam = records.filter((r) => r.kind === 'exam').length;

  const setEl = (id, val) => {
    const el = document.getElementById(id);
    if (el) el.textContent = val;
  };
  setEl('countBadge-all', countAll);
  setEl('countBadge-quran', countQuran);
  setEl('countBadge-sanad', countSanad);
  setEl('countBadge-matn', countMatn);
  setEl('countBadge-exam', countExam);

  const headerBadge = document.getElementById('historySessionsCountBadge');
  if (headerBadge) {
    headerBadge.textContent = `${countAll} سجلات`;
    headerBadge.style.display = 'inline-flex';
  }
}

function initHistoryModalView() {
  const container = document.getElementById('trackHistoryContent');
  if (!container) return;

  if (historyState.allRecords.length === 0) {
    container.innerHTML = `
      <div class="sheet-empty-state">
        <div class="empty-icon-circle"><i class='bx bx-book-bookmark'></i></div>
        <h4 class="empty-title">لا توجد سجلات مسجلة للطالب حتى الآن</h4>
        <p class="empty-subtitle">لم يتم رصد أي أوراد، جلسات إسناد، متون أو اختبارات لهذا الطالب بعد.</p>
      </div>`;
    return;
  }

  // Pre-fill today date for date pickers
  const todayIso = new Date().toISOString().split('T')[0];
  const thisMonthIso = todayIso.substring(0, 7);

  container.innerHTML = `
    <!-- 1. Multi-Type Tabs Bar -->
    <div class="history-type-tabs-container">
      <div class="history-type-tabs" role="tablist">
        <button type="button" class="history-tab-btn active" data-type="all" onclick="filterHistoryByType('all')">
          <i class='bx bx-layer'></i>
          <span>الكل</span>
          <span class="tab-count-badge" id="countBadge-all">0</span>
        </button>
        <button type="button" class="history-tab-btn" data-type="quran" onclick="filterHistoryByType('quran')">
          <i class='bx bx-book-open'></i>
          <span>أوراد القرآن</span>
          <span class="tab-count-badge" id="countBadge-quran">0</span>
        </button>
        <button type="button" class="history-tab-btn" data-type="sanad" onclick="filterHistoryByType('sanad')">
          <i class='bx bx-award'></i>
          <span>جلسات السند</span>
          <span class="tab-count-badge" id="countBadge-sanad">0</span>
        </button>
        <button type="button" class="history-tab-btn" data-type="matn" onclick="filterHistoryByType('matn')">
          <i class='bx bx-bookmarks'></i>
          <span>المتون العلمية</span>
          <span class="tab-count-badge" id="countBadge-matn">0</span>
        </button>
        <button type="button" class="history-tab-btn" data-type="exam" onclick="filterHistoryByType('exam')">
          <i class='bx bx-certification'></i>
          <span>الاختبارات</span>
          <span class="tab-count-badge" id="countBadge-exam">0</span>
        </button>
      </div>
    </div>

    <!-- 2. Date Filtering Bar -->
    <div class="history-filters-bar">
      <div class="history-filter-row">
        <div class="history-period-selector" role="group" aria-label="فترة العرض">
          <button type="button" class="period-pill-btn active" data-period="all" onclick="setHistoryDatePeriod('all')">
            الكل
          </button>
          <button type="button" class="period-pill-btn" data-period="today" onclick="setHistoryDatePeriod('today')">
            اليوم
          </button>
          <button type="button" class="period-pill-btn" data-period="month" onclick="setHistoryDatePeriod('month')">
            هذا الشهر
          </button>
          <button type="button" class="period-pill-btn" data-period="day-custom" onclick="setHistoryDatePeriod('day-custom')">
            تحديد يوم
          </button>
          <button type="button" class="period-pill-btn" data-period="month-custom" onclick="setHistoryDatePeriod('month-custom')">
            تحديد شهر
          </button>
          <button type="button" class="period-pill-btn" data-period="range" onclick="setHistoryDatePeriod('range')">
            نطاق زمني
          </button>
        </div>

        <div class="history-status-filter-wrap">
          <select id="historyStatusFilter" class="form-select history-filter-select" onchange="onHistoryStatusFilterChange(this.value)">
            <option value="all">جميع التقييمات</option>
            <option value="excellent">ممتاز</option>
            <option value="verygood">جيد جداً</option>
            <option value="good">جيد</option>
            <option value="fair">مقبول</option>
            <option value="poor">ضعيف / إعادة</option>
            <option value="unrated">لم يحدد</option>
          </select>
        </div>
      </div>

      <!-- Interactive Inputs depending on Period -->
      <div class="history-custom-date-row" id="historyDayCustomWrap" style="display: none;">
        <div class="date-input-group">
          <label for="historyCustomDayInput"><i class='bx bx-calendar'></i> اختر اليوم:</label>
          <input type="date" id="historyCustomDayInput" class="history-date-input" value="${todayIso}" onchange="applyHistoryCustomDate()">
        </div>
      </div>

      <div class="history-custom-date-row" id="historyMonthCustomWrap" style="display: none;">
        <div class="date-input-group">
          <label for="historyCustomMonthInput"><i class='bx bx-calendar'></i> اختر الشهر:</label>
          <input type="month" id="historyCustomMonthInput" class="history-date-input" value="${thisMonthIso}" onchange="applyHistoryCustomDate()">
        </div>
      </div>

      <div class="history-custom-date-row" id="historyRangeCustomWrap" style="display: none;">
        <div class="date-range-inputs">
          <div class="date-input-group">
            <label for="historyRangeFrom"><i class='bx bx-calendar-event'></i> من:</label>
            <input type="date" id="historyRangeFrom" class="history-date-input" onchange="applyHistoryCustomDate()">
          </div>
          <div class="date-input-group">
            <label for="historyRangeTo"><i class='bx bx-calendar-check'></i> إلى:</label>
            <input type="date" id="historyRangeTo" class="history-date-input" value="${todayIso}" onchange="applyHistoryCustomDate()">
          </div>
          <button type="button" class="btn-reset-range" onclick="resetHistoryDateRange()" title="إعادة تعيين النطاق">
            <i class='bx bx-reset'></i> إلغاء النطاق
          </button>
        </div>
      </div>
    </div>

    <!-- 3. Section Title & Filter summary -->
    <div class="sheet-section-title-row">
      <span class="sheet-section-title">
        <i class='bx bx-list-check'></i>
        السجلات المسجلة (<span id="historyFilteredCount">0</span>):
      </span>
      <span class="history-filter-summary-chip" id="historyFilterSummaryChip" style="display: none;">
        الفترة: الكل
      </span>
    </div>

    <!-- 4. Records List -->
    <div class="session-records-list" id="historyCardsList"></div>

    <!-- 5. Empty State Container -->
    <div class="sheet-empty-state" id="historyEmptyState" style="display: none;">
      <div class="empty-icon-circle"><i class='bx bx-search-alt'></i></div>
      <h4 class="empty-title">لا توجد سجلات تطابق الفلتر المحدد</h4>
      <p class="empty-subtitle">جرب تغيير الفترة الزمنية، أو اختيار نوع آخر من التبويبات أعلاه.</p>
      <button type="button" class="btn btn-sm btn-outline-primary mt-2" onclick="resetAllHistoryFilters()">
        <i class='bx bx-refresh'></i> إعادة ضبط جميع الفلاتر
      </button>
    </div>

    <!-- 6. Pagination Bar -->
    <div class="history-pagination-container" id="historyPaginationContainer">
      <div class="history-pagination-info">
        عرض <span id="pagStart">1</span> - <span id="pagEnd">6</span> من أصل <span id="pagTotal">0</span> سجل
      </div>
      <div class="history-pagination-controls">
        <button type="button" class="pag-btn pag-prev" id="btnPagPrev" onclick="goToHistoryPage(historyState.currentPage - 1)">
          <i class='bx bx-chevron-right'></i> السابق
        </button>
        <div class="pag-pages-chips" id="historyPageChips"></div>
        <button type="button" class="pag-btn pag-next" id="btnPagNext" onclick="goToHistoryPage(historyState.currentPage + 1)">
          التالي <i class='bx bx-chevron-left'></i>
        </button>
      </div>
    </div>
  `;

  updateTabCountBadges();
  applyHistoryFilters();
}

function filterHistoryByType(type) {
  historyState.currentType = type;
  historyState.currentPage = 1;

  document.querySelectorAll('.history-tab-btn').forEach((b) => {
    b.classList.toggle('active', b.getAttribute('data-type') === type);
  });

  applyHistoryFilters();
}

function setHistoryDatePeriod(period) {
  historyState.datePeriod = period;
  historyState.currentPage = 1;

  document.querySelectorAll('.period-pill-btn').forEach((b) => {
    b.classList.toggle('active', b.getAttribute('data-period') === period);
  });

  const dayWrap = document.getElementById('historyDayCustomWrap');
  const monthWrap = document.getElementById('historyMonthCustomWrap');
  const rangeWrap = document.getElementById('historyRangeCustomWrap');

  if (dayWrap) dayWrap.style.display = period === 'day-custom' ? 'block' : 'none';
  if (monthWrap) monthWrap.style.display = period === 'month-custom' ? 'block' : 'none';
  if (rangeWrap) rangeWrap.style.display = period === 'range' ? 'block' : 'none';

  if (period === 'day-custom') {
    const input = document.getElementById('historyCustomDayInput');
    if (input) historyState.customDay = input.value;
  } else if (period === 'month-custom') {
    const input = document.getElementById('historyCustomMonthInput');
    if (input) historyState.customMonth = input.value;
  } else if (period === 'range') {
    const fromIn = document.getElementById('historyRangeFrom');
    const toIn = document.getElementById('historyRangeTo');
    if (fromIn) historyState.rangeFrom = fromIn.value;
    if (toIn) historyState.rangeTo = toIn.value;
  }

  applyHistoryFilters();
}

function applyHistoryCustomDate() {
  const period = historyState.datePeriod;
  if (period === 'day-custom') {
    const input = document.getElementById('historyCustomDayInput');
    historyState.customDay = input ? input.value : '';
  } else if (period === 'month-custom') {
    const input = document.getElementById('historyCustomMonthInput');
    historyState.customMonth = input ? input.value : '';
  } else if (period === 'range') {
    const fromIn = document.getElementById('historyRangeFrom');
    const toIn = document.getElementById('historyRangeTo');
    historyState.rangeFrom = fromIn ? fromIn.value : '';
    historyState.rangeTo = toIn ? toIn.value : '';
  }
  historyState.currentPage = 1;
  applyHistoryFilters();
}

function resetHistoryDateRange() {
  const fromIn = document.getElementById('historyRangeFrom');
  const toIn = document.getElementById('historyRangeTo');
  if (fromIn) fromIn.value = '';
  if (toIn) toIn.value = '';
  historyState.rangeFrom = '';
  historyState.rangeTo = '';
  setHistoryDatePeriod('all');
}

function onHistoryStatusFilterChange(status) {
  historyState.statusFilter = status;
  historyState.currentPage = 1;
  applyHistoryFilters();
}

function resetAllHistoryFilters() {
  historyState.currentType = 'all';
  historyState.datePeriod = 'all';
  historyState.statusFilter = 'all';
  historyState.customDay = '';
  historyState.customMonth = '';
  historyState.rangeFrom = '';
  historyState.rangeTo = '';
  historyState.currentPage = 1;

  document.querySelectorAll('.history-tab-btn').forEach((b) => {
    b.classList.toggle('active', b.getAttribute('data-type') === 'all');
  });
  document.querySelectorAll('.period-pill-btn').forEach((b) => {
    b.classList.toggle('active', b.getAttribute('data-period') === 'all');
  });
  const sel = document.getElementById('historyStatusFilter');
  if (sel) sel.value = 'all';

  const dayWrap = document.getElementById('historyDayCustomWrap');
  const monthWrap = document.getElementById('historyMonthCustomWrap');
  const rangeWrap = document.getElementById('historyRangeCustomWrap');
  if (dayWrap) dayWrap.style.display = 'none';
  if (monthWrap) monthWrap.style.display = 'none';
  if (rangeWrap) rangeWrap.style.display = 'none';

  applyHistoryFilters();
}

function applyHistoryFilters() {
  const now = new Date();

  historyState.filteredRecords = historyState.allRecords.filter((r) => {
    // 1. Filter by Type
    if (historyState.currentType !== 'all' && r.kind !== historyState.currentType) {
      return false;
    }

    // 2. Filter by Status (matches C# AssignmentStatus: 0=notSet, 1=poor, 2=fair, 3=good, 4=veryGood, 5=excellent)
    if (historyState.statusFilter !== 'all') {
      const sf = historyState.statusFilter;
      if (sf === 'excellent' && r.status !== 5) return false;
      if (sf === 'verygood' && r.status !== 4) return false;
      if (sf === 'good' && r.status !== 3) return false;
      if (sf === 'fair' && r.status !== 2) return false;
      if (sf === 'poor' && r.status !== 1) return false;
      if (sf === 'unrated' && r.status !== 0 && r.status != null) return false;
    }

    // 3. Filter by Date
    if (historyState.datePeriod === 'today') {
      const isToday =
        r.dateObj.getFullYear() === now.getFullYear() &&
        r.dateObj.getMonth() === now.getMonth() &&
        r.dateObj.getDate() === now.getDate();
      if (!isToday) return false;
    } else if (historyState.datePeriod === 'month') {
      const isThisMonth =
        r.dateObj.getFullYear() === now.getFullYear() &&
        r.dateObj.getMonth() === now.getMonth();
      if (!isThisMonth) return false;
    } else if (historyState.datePeriod === 'day-custom') {
      if (historyState.customDay) {
        const [y, m, d] = historyState.customDay.split('-').map(Number);
        const match =
          r.dateObj.getFullYear() === y &&
          r.dateObj.getMonth() + 1 === m &&
          r.dateObj.getDate() === d;
        if (!match) return false;
      }
    } else if (historyState.datePeriod === 'month-custom') {
      if (historyState.customMonth) {
        const [y, m] = historyState.customMonth.split('-').map(Number);
        const match =
          r.dateObj.getFullYear() === y &&
          r.dateObj.getMonth() + 1 === m;
        if (!match) return false;
      }
    } else if (historyState.datePeriod === 'range') {
      if (historyState.rangeFrom) {
        const fromD = new Date(historyState.rangeFrom + 'T00:00:00');
        if (r.dateObj < fromD) return false;
      }
      if (historyState.rangeTo) {
        const toD = new Date(historyState.rangeTo + 'T23:59:59');
        if (r.dateObj > toD) return false;
      }
    }

    return true;
  });

  const countEl = document.getElementById('historyFilteredCount');
  if (countEl) countEl.textContent = historyState.filteredRecords.length;

  renderHistoryCurrentPage();
}

function goToHistoryPage(page) {
  const totalPages = Math.ceil(historyState.filteredRecords.length / historyState.pageSize) || 1;
  if (page < 1) page = 1;
  if (page > totalPages) page = totalPages;
  historyState.currentPage = page;
  renderHistoryCurrentPage();

  const container = document.getElementById('historyCardsList');
  if (container) {
    container.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
  }
}

function renderHistoryCurrentPage() {
  const listEl = document.getElementById('historyCardsList');
  const emptyEl = document.getElementById('historyEmptyState');
  const pagEl = document.getElementById('historyPaginationContainer');
  if (!listEl) return;

  const total = historyState.filteredRecords.length;
  const totalPages = Math.ceil(total / historyState.pageSize) || 1;

  if (historyState.currentPage > totalPages) historyState.currentPage = totalPages;
  if (historyState.currentPage < 1) historyState.currentPage = 1;

  if (total === 0) {
    listEl.innerHTML = '';
    if (emptyEl) emptyEl.style.display = 'block';
    if (pagEl) pagEl.style.display = 'none';
    return;
  }

  if (emptyEl) emptyEl.style.display = 'none';
  if (pagEl) pagEl.style.display = 'flex';

  const startIndex = (historyState.currentPage - 1) * historyState.pageSize;
  const endIndex = Math.min(startIndex + historyState.pageSize, total);
  const pageItems = historyState.filteredRecords.slice(startIndex, endIndex);

  // Pagination texts & buttons
  const setEl = (id, val) => {
    const el = document.getElementById(id);
    if (el) el.textContent = val;
  };
  setEl('pagStart', startIndex + 1);
  setEl('pagEnd', endIndex);
  setEl('pagTotal', total);

  const prevBtn = document.getElementById('btnPagPrev');
  const nextBtn = document.getElementById('btnPagNext');
  if (prevBtn) prevBtn.disabled = historyState.currentPage <= 1;
  if (nextBtn) nextBtn.disabled = historyState.currentPage >= totalPages;

  const chipsContainer = document.getElementById('historyPageChips');
  if (chipsContainer) {
    let chipsHtml = '';
    for (let p = 1; p <= totalPages; p++) {
      if (totalPages > 7) {
        if (p > 1 && p < historyState.currentPage - 1 && p === 2) {
          chipsHtml += `<span class="px-1 text-muted">...</span>`;
          continue;
        }
        if (p > historyState.currentPage + 1 && p < totalPages && p === totalPages - 1) {
          chipsHtml += `<span class="px-1 text-muted">...</span>`;
          continue;
        }
        if (p > 2 && p < historyState.currentPage - 1) continue;
        if (p > historyState.currentPage + 1 && p < totalPages - 1) continue;
      }
      chipsHtml += `
        <button type="button" class="pag-chip ${p === historyState.currentPage ? 'active' : ''}" onclick="goToHistoryPage(${p})">
          ${p}
        </button>`;
    }
    chipsContainer.innerHTML = chipsHtml;
  }

  // Render cards with identical high-quality design
  let html = '';
  pageItems.forEach((s) => {
    const { dateFormatted, timeFormatted } = formatHistoryDate(s.assignedDate);
    const verdict = getVerdictInfo(s);

    const statusKeyMap = { 5: 'excellent', 4: 'verygood', 3: 'good', 2: 'fair', 1: 'poor', 0: 'notset' };
    const statusKey = statusKeyMap[s.status] || 'notset';
    const statusNames = { 5: 'ممتاز', 4: 'جيد جداً', 3: 'جيد', 2: 'مقبول', 1: 'ضعيف', 0: 'لم يحدد' };
    const currentStatusName = statusNames[s.status] || s.statusName || 'لم يحدد';

    const fromSurahText = getArabicSurahText(s.fromSurah, s.fromSurahName);
    const toSurahText = getArabicSurahText(s.toSurah, s.toSurahName);

    // Kind Icon
    const kindIcon =
      s.kind === 'sanad' ? 'bx-award' :
      s.kind === 'quran' ? 'bx-book-open' :
      s.kind === 'matn' ? 'bx-bookmarks' : 'bx-certification';

    // 1. Recitation / Scope Journey Box depending on kind (Mobile-First Clarity)
    let scopeBoxHtml = '';
    if (s.kind === 'sanad' || s.kind === 'quran') {
      const scopeLabel = s.kind === 'sanad' ? 'نطاق التلاوة' : 'نطاق الورد والتسميع';
      const fromAyahDisplay = s.fromAyah ? `آية ${s.fromAyah}` : (s.fromPage ? `صفحة ${s.fromPage}` : (s.fromJuz ? `الجزء ${s.fromJuz}` : ''));
      const toAyahDisplay = s.toAyah ? `آية ${s.toAyah}` : (s.fromAyah ? `آية ${s.fromAyah}` : (s.toJuz ? `الجزء ${s.toJuz}` : ''));

      const cleanFromSurah = (fromSurahText || '').replace(/^سورة\s+/, '').trim();
      const cleanToSurah = (toSurahText || '').replace(/^سورة\s+/, '').trim();
      const isSingleSurah = !cleanToSurah || cleanFromSurah === cleanToSurah;
      const mainSurahName = cleanFromSurah || cleanToSurah || 'المقرر';

      if (isSingleSurah) {
        scopeBoxHtml = `
          <div class="recitation-journey-box single-surah-box">
            <div class="journey-header-bar">
              <span class="journey-label">
                <i class='bx ${s.kind === 'sanad' ? 'bx-book-reader' : 'bx-book-open'}'></i>
                ${scopeLabel}
              </span>
              ${s.amount ? `
              <span class="journey-amount-tag">
                <i class='bx bx-book-open'></i>
                <span>${s.amount} ${s.unitText || 'صفحات'}</span>
              </span>` : ''}
            </div>

            <div class="journey-single-surah-view">
              <div class="journey-surah-prominent-row">
                <span class="journey-surah-icon-badge">
                  <i class='bx bxs-book-open'></i>
                </span>
                <span class="journey-surah-title-text">سورة ${mainSurahName}</span>
                ${s.fromJuz ? `<span class="journey-juz-tag">الجزء ${s.fromJuz}</span>` : ''}
              </div>

              <div class="journey-ayah-flow-track">
                <div class="ayah-flow-item start-item">
                  <span class="flow-badge">من</span>
                  <span class="flow-val">${fromAyahDisplay || 'آية 1'}</span>
                </div>
                <div class="ayah-flow-connector" aria-hidden="true">
                  <i class='bx bx-left-arrow-alt'></i>
                </div>
                <div class="ayah-flow-item end-item">
                  <span class="flow-badge">إلى</span>
                  <span class="flow-val">${toAyahDisplay || 'نهاية المقدار'}</span>
                </div>
              </div>
            </div>
          </div>`;
      } else {
        scopeBoxHtml = `
          <div class="recitation-journey-box multi-surah-box">
            <div class="journey-header-bar">
              <span class="journey-label">
                <i class='bx ${s.kind === 'sanad' ? 'bx-book-reader' : 'bx-book-open'}'></i>
                ${scopeLabel}
              </span>
              ${s.amount ? `
              <span class="journey-amount-tag">
                <i class='bx bx-book-open'></i>
                <span>${s.amount} ${s.unitText || 'صفحات'}</span>
              </span>` : ''}
            </div>

            <div class="journey-flow-track">
              <div class="journey-node start-node">
                <span class="node-badge">من</span>
                <div class="node-info">
                  <span class="node-surah">سورة ${cleanFromSurah}</span>
                  <span class="node-ayah">${fromAyahDisplay || 'آية 1'}</span>
                </div>
              </div>

              <div class="journey-connector" aria-hidden="true">
                <span class="connector-line"></span>
                <i class='bx bx-left-arrow-alt connector-icon'></i>
              </div>

              <div class="journey-node end-node">
                <span class="node-badge">إلى</span>
                <div class="node-info">
                  <span class="node-surah">سورة ${cleanToSurah}</span>
                  <span class="node-ayah">${toAyahDisplay || 'نهاية المقدار'}</span>
                </div>
              </div>
            </div>
          </div>`;
      }
    } else if (s.kind === 'matn') {
      scopeBoxHtml = `
        <div class="recitation-journey-box matn-mode">
          <div class="journey-header-bar">
            <span class="journey-label">
              <i class='bx bx-bookmarks'></i>
              نطاق تسميع المتن
            </span>
            ${s.amount ? `
            <span class="journey-amount-tag">
              <i class='bx bx-list-ol'></i>
              <span>${s.amount} ${s.unitText || 'أبيات'}</span>
            </span>` : ''}
          </div>

          <div class="journey-single-surah-view">
            <div class="journey-surah-prominent-row">
              <span class="journey-surah-icon-badge matn-badge">
                <i class='bx bxs-bookmarks'></i>
              </span>
              <span class="journey-surah-title-text">${s.matnTitle || 'متن علمي'}</span>
              ${s.chapterName ? `<span class="journey-juz-tag">باب: ${s.chapterName}</span>` : ''}
            </div>

            <div class="journey-ayah-flow-track">
              <div class="ayah-flow-item start-item" style="flex: 1;">
                <span class="flow-badge">الموضع</span>
                <span class="flow-val">${s.fromNumber || s.toNumber ? `من بيت ${s.fromNumber || 1} إلى ${s.toNumber || s.amount || 1}` : (s.chapterName || 'كامل المقرر')}</span>
              </div>
            </div>
          </div>
        </div>`;
    } else if (s.kind === 'exam') {
      scopeBoxHtml = `
        <div class="recitation-journey-box exam-mode">
          <div class="journey-header-bar">
            <span class="journey-label">
              <i class='bx bx-certification'></i>
              تفاصيل الاختبار والتقييم
            </span>
            <span class="journey-amount-tag">
              <i class='bx bx-award'></i>
              <span>الدرجة: ${s.score || 0}%</span>
            </span>
          </div>

          <div class="journey-single-surah-view">
            <div class="journey-surah-prominent-row">
              <span class="journey-surah-icon-badge exam-badge">
                <i class='bx bxs-certification'></i>
              </span>
              <span class="journey-surah-title-text">${s.coveredRange || 'المقرر كاملاً'}</span>
              <span class="journey-juz-tag ${s.passed ? 'tag-pass' : 'tag-fail'}">${s.passed ? 'تم الاجتياز' : 'إعادة'}</span>
            </div>

            <div class="journey-ayah-flow-track">
              <div class="ayah-flow-item start-item" style="flex: 1;">
                <span class="flow-badge">المختبِر</span>
                <span class="flow-val">الشيخ ${s.examinerName || 'معلم الحلقة'}</span>
              </div>
            </div>
          </div>
        </div>`;
    }

    // 2. Metrics Strip (3 Balanced Columns)
    let metricsHtml = '';
    if (s.kind === 'sanad') {
      metricsHtml = `
        <div class="evaluation-metrics-grid">
          <div class="metric-cell ${s.majorMistakes > 0 ? 'has-mistake' : ''}">
            <div class="metric-head">
              <span class="metric-dot dot-red"></span>
              <span class="metric-title">لحن جلي</span>
            </div>
            <span class="metric-val">${s.majorMistakes || 0}</span>
          </div>
          <div class="metric-cell ${s.minorMistakes > 0 ? 'has-mistake' : ''}">
            <div class="metric-head">
              <span class="metric-dot dot-yellow"></span>
              <span class="metric-title">لحن خفي</span>
            </div>
            <span class="metric-val">${s.minorMistakes || 0}</span>
          </div>
          <div class="metric-cell ${s.prompts > 0 ? 'has-mistake' : ''}">
            <div class="metric-head">
              <span class="metric-dot dot-blue"></span>
              <span class="metric-title">ترديد وفتح</span>
            </div>
            <span class="metric-val">${s.prompts || 0}</span>
          </div>
        </div>`;
    } else if (s.kind === 'quran') {
      metricsHtml = `
        <div class="evaluation-metrics-grid">
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-blue"></span>
              <span class="metric-title">نوع الورد</span>
            </div>
            <span class="metric-val" style="font-size: 0.84rem;">${s.typeName || 'تسميع'}</span>
          </div>
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-yellow"></span>
              <span class="metric-title">المقدار</span>
            </div>
            <span class="metric-val" style="font-size: 0.84rem;">${s.amount ? `${s.amount} ${s.unitText || ''}` : '-'}</span>
          </div>
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-red"></span>
              <span class="metric-title">حالة الإنجاز</span>
            </div>
            <span class="metric-val" style="font-size: 0.84rem; color: ${s.isCompleted ? '#059669' : '#d97706'};">
              ${s.isCompleted ? 'مكتمل' : 'معلق'}
            </span>
          </div>
        </div>`;
    } else if (s.kind === 'matn') {
      metricsHtml = `
        <div class="evaluation-metrics-grid">
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-yellow"></span>
              <span class="metric-title">المتن</span>
            </div>
            <span class="metric-val" style="font-size: 0.82rem;">${s.matnTitle || 'متن علمي'}</span>
          </div>
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-blue"></span>
              <span class="metric-title">الأداء</span>
            </div>
            <span class="metric-val" style="font-size: 0.84rem;">${s.performanceTypeName || 'حفظ'}</span>
          </div>
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-red"></span>
              <span class="metric-title">الوحدة</span>
            </div>
            <span class="metric-val" style="font-size: 0.84rem;">${s.unitText || 'أبيات'}</span>
          </div>
        </div>`;
    } else if (s.kind === 'exam') {
      metricsHtml = `
        <div class="evaluation-metrics-grid">
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-blue"></span>
              <span class="metric-title">نوع الاختبار</span>
            </div>
            <span class="metric-val" style="font-size: 0.82rem;">${s.kindName}</span>
          </div>
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-yellow"></span>
              <span class="metric-title">الدرجة</span>
            </div>
            <span class="metric-val">${s.score || 0} / 100</span>
          </div>
          <div class="metric-cell">
            <div class="metric-head">
              <span class="metric-dot dot-red"></span>
              <span class="metric-title">النتيجة</span>
            </div>
            <span class="metric-val" style="font-size: 0.84rem; color: ${s.passed ? '#059669' : '#dc2626'};">
              ${s.passed ? 'ناجح' : 'إعادة'}
            </span>
          </div>
        </div>`;
    }

    // 3. Continuity Callout
    let continuityHtml = '';
    if (s.continuityOverrideReason && s.continuityOverrideReason.trim().length > 0) {
      continuityHtml = `
        <div class="record-continuity-callout">
          <i class='bx bx-git-branch'></i>
          <div>
            <strong>مبرر التخطي:</strong>
            <span>${s.continuityOverrideReason}</span>
          </div>
        </div>`;
    }

    // 4. Notes Section
    const noteText = s.note || '';

    // 5. Rating & Footer
    const isExam = s.kind === 'exam';

    html += `
      <div class="session-record-card" id="history-card-${s.id}" data-id="${s.id}" data-kind="${s.kind}">
        <!-- Top Bar: Date, Time & Verdict (Mobile-Optimized Header) -->
        <div class="record-card-header">
          <div class="record-header-top-row">
            <div class="record-meta-group">
              <span class="record-date-pill">
                <i class='bx bx-calendar'></i>
                <span>${dateFormatted}</span>
              </span>
              ${timeFormatted ? `
              <span class="record-time-pill">
                <i class='bx bx-time-five'></i>
                <span>${timeFormatted}</span>
              </span>` : ''}
            </div>

            <div class="record-verdict-group">
              <span class="record-verdict-badge ${verdict.badgeClass}">
                <i class='bx ${verdict.icon}'></i>
                <span>${verdict.text}</span>
              </span>
            </div>
          </div>

          <div class="record-header-badge-row">
            <span class="record-kind-pill kind-${s.kind}">
              <i class='bx ${kindIcon}'></i>
              <span>${s.kindName}</span>
            </span>
          </div>
        </div>

        ${scopeBoxHtml}
        ${metricsHtml}
        ${continuityHtml}

        <!-- Notes Section -->
        <div class="record-notes-section" id="notes-view-${s.id}">
          ${noteText ? `
          <div class="record-note-bubble" onclick="toggleEditHistoryNote('${s.id}')" title="انقر لتعديل الملاحظة">
            <div class="note-bubble-top">
              <span class="note-author-tag">
                <i class='bx bx-message-square-detail'></i>
                <span>ملاحظة المعلم</span>
              </span>
              <button type="button" class="btn-note-edit-icon" title="تعديل">
                <i class='bx bx-pencil'></i>
              </button>
            </div>
            <p class="note-bubble-body" id="note-display-${s.id}">${noteText}</p>
          </div>` : `
          <button type="button" class="btn-add-note-dash" onclick="toggleEditHistoryNote('${s.id}')">
            <i class='bx bx-plus-circle'></i>
            <span>إضافة ملاحظة توجيهية للجلسة</span>
          </button>`}
        </div>

        <!-- Inline Note Editor -->
        <div class="record-note-editor" id="notes-edit-${s.id}" style="display: none;">
          <textarea class="form-control record-note-textarea" id="note-input-${s.id}" rows="2" placeholder="اكتب ملاحظة أو توجيه للطالب هنا...">${noteText}</textarea>
          <div class="note-editor-actions">
            <button type="button" class="btn-editor-save" onclick="saveHistoryNote('${s.id}', '${s.kind}')">
              <i class='bx bx-check'></i> حفظ الملاحظة
            </button>
            <button type="button" class="btn-editor-cancel" onclick="toggleEditHistoryNote('${s.id}')">
              إلغاء
            </button>
          </div>
        </div>

        ${!isExam ? `
        <!-- Rating & Footer -->
        <div class="record-card-footer">
          <div class="rating-strip-section">
            <div class="rating-strip-header">
              <span class="rating-header-title">تقييم الورد:</span>
              <span class="rating-current-status status-${statusKey}" id="badge-status-${s.id}">
                ${currentStatusName}
              </span>
            </div>
            <div class="rating-segmented-slider" id="segmented-${s.id}">
              <button type="button" class="seg-chip seg-excellent ${s.status === 5 ? 'active' : ''}"
                      onclick="updateHistoryRecordStatus('${s.id}', 5, 'ممتاز', '${s.kind}')" title="ممتاز">
                ممتاز
              </button>
              <button type="button" class="seg-chip seg-verygood ${s.status === 4 ? 'active' : ''}"
                      onclick="updateHistoryRecordStatus('${s.id}', 4, 'جيد جداً', '${s.kind}')" title="جيد جداً">
                جيد جداً
              </button>
              <button type="button" class="seg-chip seg-good ${s.status === 3 ? 'active' : ''}"
                      onclick="updateHistoryRecordStatus('${s.id}', 3, 'جيد', '${s.kind}')" title="جيد">
                جيد
              </button>
              <button type="button" class="seg-chip seg-fair ${s.status === 2 ? 'active' : ''}"
                      onclick="updateHistoryRecordStatus('${s.id}', 2, 'مقبول', '${s.kind}')" title="مقبول">
                مقبول
              </button>
              <button type="button" class="seg-chip seg-poor ${s.status === 1 ? 'active' : ''}"
                      onclick="updateHistoryRecordStatus('${s.id}', 1, 'ضعيف', '${s.kind}')" title="ضعيف">
                ضعيف
              </button>
            </div>
          </div>

          <div class="record-action-bottom">
            <button type="button" class="btn-delete-record-subtle" onclick="deleteHistoryRecord('${s.id}', '${s.kind}')" title="حذف هذا السجل">
              <i class='bx bx-trash'></i>
              <span>حذف هذا السجل</span>
            </button>
          </div>
        </div>` : `
        <div class="record-card-footer">
          <div class="record-action-bottom">
            <button type="button" class="btn-delete-record-subtle" onclick="deleteHistoryRecord('${s.id}', '${s.kind}')" title="حذف هذا التقييم">
              <i class='bx bx-trash'></i>
              <span>حذف هذا التقييم</span>
            </button>
          </div>
        </div>`}
      </div>`;
  });

  listEl.innerHTML = html;
}

async function updateHistoryRecordStatus(id, statusCode, statusName, kind) {
  const card = document.getElementById(`history-card-${id}`);
  const seg = document.getElementById(`segmented-${id}`);
  const badge = document.getElementById(`badge-status-${id}`);

  if (seg) {
    seg.querySelectorAll('.seg-chip, .seg-btn').forEach((b) => b.classList.remove('active'));
    const btnMap = {
      5: '.seg-excellent',
      4: '.seg-verygood',
      3: '.seg-good',
      2: '.seg-fair',
      1: '.seg-poor',
    };
    const activeBtn = seg.querySelector(btnMap[statusCode]);
    if (activeBtn) activeBtn.classList.add('active');
  }

  if (badge) {
    const keyMap = {
      5: 'excellent',
      4: 'verygood',
      3: 'good',
      2: 'fair',
      1: 'poor',
    };
    badge.className = `rating-current-status status-${keyMap[statusCode] || 'notset'}`;
    badge.textContent = statusName;
  }

  const item = historyState.allRecords.find((r) => String(r.id) === String(id));
  if (item) {
    item.status = statusCode;
    item.statusName = statusName;

    // Also update top verdict badge immediately for Quran & Matn records
    if (card && kind !== 'sanad' && kind !== 'exam') {
      const verdictBadge = card.querySelector('.record-verdict-badge');
      if (verdictBadge) {
        const verdict = getVerdictInfo(item);
        verdictBadge.className = `record-verdict-badge ${verdict.badgeClass}`;
        verdictBadge.innerHTML = `<i class='bx ${verdict.icon}'></i><span>${verdict.text}</span>`;
      }
    }
  }

  const csrfToken = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

  try {
    let res;
    if (kind === 'sanad') {
      res = await fetch('/Teacher/Sanad/UpdateSessionStatus', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: csrfToken },
        body: JSON.stringify({ SessionId: id, Status: statusCode }),
      });
    } else {
      const statusStrMap = { 5: 'excellent', 4: 'veryGood', 3: 'good', 2: 'fair', 1: 'poor' };
      res = await fetch('/Teacher/Wird/UpdateStatus', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: csrfToken },
        body: JSON.stringify({ Id: id, Status: statusStrMap[statusCode] || 'excellent' }),
      });
    }

    const data = await res.json();
    if (res.ok && data.success !== false) {
      if (card) {
        card.style.boxShadow = '0 0 0 2px #10b981';
        setTimeout(() => {
          card.style.boxShadow = '';
        }, 700);
      }
    } else {
      safeAlert('تنبيه', data.message || 'تعذر تحديث التقييم', 'warning', true);
    }
  } catch (err) {
    safeAlert('خطأ', 'فشل في الاتصال بالخادم: ' + err.message, 'error', true);
  }
}

function updateHistorySessionStatus(sessionId, statusCode, statusName) {
  return updateHistoryRecordStatus(sessionId, statusCode, statusName, 'sanad');
}

function toggleEditHistoryNote(id) {
  const viewEl = document.getElementById(`notes-view-${id}`);
  const editEl = document.getElementById(`notes-edit-${id}`);
  if (!editEl) return;

  if (editEl.style.display === 'none' || editEl.style.display === '') {
    editEl.style.display = 'block';
    if (viewEl) viewEl.style.display = 'none';
    const input = document.getElementById(`note-input-${id}`);
    if (input) input.focus();
  } else {
    editEl.style.display = 'none';
    if (viewEl) viewEl.style.display = 'block';
  }
}

function toggleEditSessionNote(sessionId) {
  toggleEditHistoryNote(sessionId);
}

async function saveHistoryNote(id, kind) {
  const input = document.getElementById(`note-input-${id}`);
  const viewEl = document.getElementById(`notes-view-${id}`);
  const noteText = input ? input.value.trim() : '';
  const csrfToken = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

  try {
    let res;
    if (kind === 'sanad') {
      res = await fetch('/Teacher/Sanad/UpdateSessionNote', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: csrfToken },
        body: JSON.stringify({ SessionId: id, Note: noteText }),
      });
    } else {
      res = await fetch('/Teacher/Wird/UpdateWirdNote', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: csrfToken },
        body: JSON.stringify({ Id: id, Note: noteText }),
      });
    }

    const data = await res.json();
    if (res.ok && data.success !== false) {
      const item = historyState.allRecords.find((r) => String(r.id) === String(id));
      if (item) item.note = noteText;

      if (viewEl) {
        if (noteText) {
          viewEl.innerHTML = `
            <div class="record-note-bubble" onclick="toggleEditHistoryNote('${id}')" title="انقر لتعديل الملاحظة">
              <div class="note-bubble-top">
                <span class="note-author-tag">
                  <i class='bx bx-message-square-detail'></i>
                  <span>ملاحظة المعلم</span>
                </span>
                <button type="button" class="btn-note-edit-icon" title="تعديل">
                  <i class='bx bx-pencil'></i>
                </button>
              </div>
              <p class="note-bubble-body" id="note-display-${id}">${noteText}</p>
            </div>`;
        } else {
          viewEl.innerHTML = `
            <button type="button" class="btn-add-note-dash" onclick="toggleEditHistoryNote('${id}')">
              <i class='bx bx-plus-circle'></i>
              <span>إضافة ملاحظة توجيهية للجلسة</span>
            </button>`;
        }
      }
      toggleEditHistoryNote(id);
    } else {
      safeAlert('تنبيه', data.message || 'تعذر حفظ الملاحظة', 'warning', true);
    }
  } catch (err) {
    safeAlert('خطأ', 'فشل في الاتصال بالخادم: ' + err.message, 'error', true);
  }
}

function saveSessionNote(sessionId) {
  return saveHistoryNote(sessionId, 'sanad');
}

async function deleteHistoryRecord(id, kind) {
  const hiddenModals = hideActiveModals();

  let confirmed = false;
  if (typeof Swal !== 'undefined') {
    const result = await Swal.fire({
      title: 'هل أنت متأكد؟',
      text: 'سيتم حذف هذا السجل بشكل نهائي.',
      icon: 'warning',
      showCancelButton: true,
      confirmButtonColor: '#ef4444',
      cancelButtonColor: '#64748b',
      confirmButtonText: 'نعم، احذف السجل',
      cancelButtonText: 'إلغاء',
      customClass: { container: 'swal2-high-zindex' },
    });
    confirmed = result.isConfirmed;
  } else {
    confirmed = confirm('هل أنت متأكد من حذف هذا السجل؟');
  }

  if (!confirmed) {
    restoreHiddenModals(hiddenModals);
    return;
  }

  const csrfToken = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

  try {
    let res;
    if (kind === 'sanad') {
      res = await fetch(`/Teacher/Sanad/DeleteSession?sessionId=${encodeURIComponent(id)}`, {
        method: 'POST',
        headers: { RequestVerificationToken: csrfToken },
      });
    } else {
      res = await fetch(`/Teacher/Wird/Delete?id=${encodeURIComponent(id)}`, {
        method: 'POST',
        headers: { RequestVerificationToken: csrfToken },
      });
    }

    const data = await res.json();
    restoreHiddenModals(hiddenModals);

    if (res.ok && data.success !== false) {
      historyState.allRecords = historyState.allRecords.filter((r) => String(r.id) !== String(id));
      updateTabCountBadges();
      applyHistoryFilters();

      if (typeof Swal !== 'undefined') {
        Swal.fire({
          toast: true,
          position: 'top-end',
          icon: 'success',
          title: 'تم حذف السجل بنجاح',
          showConfirmButton: false,
          timer: 2200,
          customClass: { container: 'swal2-high-zindex' },
        });
      }
    } else {
      safeAlert('تنبيه', data.message || 'تعذر حذف السجل', 'warning', true);
    }
  } catch (err) {
    restoreHiddenModals(hiddenModals);
    safeAlert('خطأ', 'فشل في الاتصال بالخادم: ' + err.message, 'error', true);
  }
}

function deleteHistorySession(sessionId, trackId) {
  return deleteHistoryRecord(sessionId, 'sanad');
}

function closeTrackHistoryModal() {
  const modal = document.getElementById('trackHistoryModal');
  if (modal) {
    modal.classList.remove('active');
    modal.style.display = 'none';
  }
  document.body.style.overflow = '';
}

// Window global bindings for inline HTML handlers
window.filterHistoryByType = filterHistoryByType;
window.setHistoryDatePeriod = setHistoryDatePeriod;
window.applyHistoryCustomDate = applyHistoryCustomDate;
window.resetHistoryDateRange = resetHistoryDateRange;
window.onHistoryStatusFilterChange = onHistoryStatusFilterChange;
window.resetAllHistoryFilters = resetAllHistoryFilters;
window.goToHistoryPage = goToHistoryPage;
window.updateHistoryRecordStatus = updateHistoryRecordStatus;
window.toggleEditHistoryNote = toggleEditHistoryNote;
window.saveHistoryNote = saveHistoryNote;
window.deleteHistoryRecord = deleteHistoryRecord;
window.deleteHistorySession = deleteHistorySession;
window.closeTrackHistoryModal = closeTrackHistoryModal;

function openSanadDrawerForStudent(studentId, index, studentName) {
  hideActiveModals('drawerPanel');

  if (index !== undefined && index !== null && index >= 0) {
    window.selectedStudentIndex = index;
  }
  if (typeof openWirdModal === 'function') {
    openWirdModal(studentId, studentName);
  } else if (typeof openWirdDrawer === 'function') {
    openWirdDrawer();
  }
}

// Modal closing helpers
function initSanadIndexModals() {
  document.querySelectorAll('.modal-overlay').forEach((overlay) => {
    overlay.addEventListener('click', function (e) {
      if (e.target === this) {
        this.classList.remove('active');
        this.style.display = 'none';
        document.body.style.overflow = '';
      }
    });
  });

  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') {
      document.querySelectorAll('.modal-overlay.active').forEach((m) => {
        m.classList.remove('active');
        m.style.display = 'none';
      });
      document.body.style.overflow = '';
    }
  });
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', initSanadIndexModals);
} else {
  initSanadIndexModals();
}
