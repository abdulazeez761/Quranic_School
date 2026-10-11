/**
 * ============================================================================
 * Sanad & Ijaza Drawer Configuration & Hooks
 * ============================================================================
 * Loaded before shared wird drawer scripts on the Sanad teacher portal page.
 * Replaces Quran wird card types with a single "العرض على الشيخ" recitation card,
 * points endpoints to SanadController, and binds mistake counters & result chips.
 * ============================================================================
 */

// 1. Single card configuration for Sanad / Ijaza recitation sitting
window.WIRD_TYPE_CONFIG = {
  sanad: {
    id: 'sanad',
    title: 'العرض على الشيخ',
    typeCode: 0,
    defaultUnit: 0, // Pages
    activeByDefault: true,
  },
};

// 2. Endpoints pointing to SanadController
window.WIRD_DRAWER_ENDPOINTS = {
  context: '/Teacher/Sanad/GetStudentSanadContext',
  save: '/Teacher/Sanad/RecordSessions',
  students: '/Teacher/Student/GetClassStudentsForDrawer',
};

// 3. Shared Drawer Hooks for Extras (Mistakes, Result, Continuity Override, Track Info)
window.WIRD_DRAWER_HOOKS = {
  /**
   * Called when student context is loaded from server
   */
  applyExtra: function (typeKey, wirdState, todayWird, contextData) {
    if (typeKey !== 'sanad') return;

    const extras = contextData?.todayExtras || todayWird || {};
    wirdState.todaySessionId = extras.sessionId || todayWird?.id || null;
    wirdState.hasTodaySession = !!(todayWird || extras.sessionId);
    wirdState.todayData = {
      amount: wirdState.amount,
      amountUnit: wirdState.amountUnit,
      fromSurah: wirdState.fromSurah,
      fromAyah: wirdState.fromAyah,
      toSurah: wirdState.toSurah,
      toAyah: wirdState.toAyah,
      status: wirdState.status,
      note: wirdState.note,
      majorMistakes: extras.majorMistakes ?? 0,
      minorMistakes: extras.minorMistakes ?? 0,
      prompts: extras.prompts ?? 0,
      result: extras.result ?? 1,
      continuityOverrideReason: extras.continuityOverrideReason ?? '',
    };

    // By default, if the student has a session today, we default to new session mode (sessionId = null)
    // so the teacher can assign more than one wird per day!
    wirdState.sessionId = null;
    wirdState.majorMistakes = 0;
    wirdState.minorMistakes = 0;
    wirdState.prompts = 0;
    wirdState.result = 1; // 1 = Accepted
    wirdState.continuityOverrideReason = '';

    // Update Track Badge in Drawer Header if track info is returned
    if (contextData?.track) {
      updateSanadTrackHeader(contextData.track);

      wirdState.active = true;
      if (contextData.track.lastSurah && contextData.track.lastAyah) {
        const nextPos = getNextQuranPosition(
          contextData.track.lastSurah,
          contextData.track.lastAyah,
        );
        wirdState.fromSurah = nextPos.surah;
        wirdState.fromAyah = String(nextPos.ayah);
        wirdState.toSurah = nextPos.surah;
      }
    } else {
      showStartTrackPrompt(contextData?.student);
    }
  },

  /**
   * Called when constructing payload to send to backend
   */
  collectExtra: function (typeKey, w) {
    if (typeKey !== 'sanad') return {};

    const majorInput = document.getElementById('majorMistakes-sanad');
    const minorInput = document.getElementById('minorMistakes-sanad');
    const promptsInput = document.getElementById('prompts-sanad');
    const overrideInput = document.getElementById('continuityOverride-sanad');

    const activeResultChip = document.querySelector(
      '.sanad-result-chip.is-active',
    );
    const resultVal = activeResultChip
      ? parseInt(activeResultChip.getAttribute('data-result'), 10)
      : w.result || 1;

    return {
      SessionId: w.sessionId || null,
      MajorMistakes: majorInput
        ? parseInt(majorInput.value, 10) || 0
        : w.majorMistakes || 0,
      MinorMistakes: minorInput
        ? parseInt(minorInput.value, 10) || 0
        : w.minorMistakes || 0,
      Prompts: promptsInput
        ? parseInt(promptsInput.value, 10) || 0
        : w.prompts || 0,
      Result: resultVal,
      ContinuityOverrideReason: overrideInput
        ? overrideInput.value.trim()
        : w.continuityOverrideReason || null,
    };
  },

  /**
   * Called when rendering fields for current student
   */
  renderExtra: function (typeKey, wird, student) {
    if (typeKey !== 'sanad') return;

    const modeRow = document.getElementById('sanadSessionModeRow');
    if (modeRow) {
      modeRow.style.display = wird.hasTodaySession ? 'flex' : 'none';
    }
    updateModeButtonsUi(wird.sessionId ? 'edit' : 'new');

    // Populate mistake inputs
    const majorInput = document.getElementById('majorMistakes-sanad');
    if (majorInput) majorInput.value = wird.majorMistakes ?? 0;

    const minorInput = document.getElementById('minorMistakes-sanad');
    if (minorInput) minorInput.value = wird.minorMistakes ?? 0;

    const promptsInput = document.getElementById('prompts-sanad');
    if (promptsInput) promptsInput.value = wird.prompts ?? 0;

    const overrideInput = document.getElementById('continuityOverride-sanad');
    if (overrideInput)
      overrideInput.value = wird.continuityOverrideReason ?? '';

    // Result chips
    const resVal = wird.result ?? 1;
    document.querySelectorAll('.sanad-result-chip').forEach((chip) => {
      const val = parseInt(chip.getAttribute('data-result'), 10);
      chip.classList.toggle('is-active', val === resVal);
    });
  },
};

window.setSanadDrawerMode = function (mode) {
  const student = window.classStudents?.[window.selectedStudentIndex];
  if (!student || !student.wirds?.sanad) return;

  const wird = student.wirds.sanad;
  if (mode === 'edit') {
    wird.sessionId = wird.todaySessionId;
    if (wird.todayData) {
      wird.amount = wird.todayData.amount;
      wird.fromSurah = wird.todayData.fromSurah;
      wird.fromAyah = wird.todayData.fromAyah;
      wird.toSurah = wird.todayData.toSurah;
      wird.toAyah = wird.todayData.toAyah;
      wird.status = wird.todayData.status;
      wird.note = wird.todayData.note;
      wird.majorMistakes = wird.todayData.majorMistakes;
      wird.minorMistakes = wird.todayData.minorMistakes;
      wird.prompts = wird.todayData.prompts;
      wird.result = wird.todayData.result;
      wird.continuityOverrideReason = wird.todayData.continuityOverrideReason;
    }
  } else {
    wird.sessionId = null;
    wird.amount = null;
    wird.note = '';
    wird.majorMistakes = 0;
    wird.minorMistakes = 0;
    wird.prompts = 0;
    wird.result = 1;
    wird.continuityOverrideReason = '';
    const track = student.trackSummary;
    if (track && track.lastSurah && track.lastAyah) {
      const nextPos = getNextQuranPosition(track.lastSurah, track.lastAyah);
      wird.fromSurah = nextPos.surah;
      wird.fromAyah = String(nextPos.ayah);
      wird.toSurah = nextPos.surah;
    }
  }

  if (typeof renderWirdsForCurrentStudent === 'function') {
    renderWirdsForCurrentStudent();
  }
  updateModeButtonsUi(mode);
};

function updateModeButtonsUi(mode) {
  const btnNew = document.getElementById('btnModeNewSession');
  const btnEdit = document.getElementById('btnModeEditSession');
  if (btnNew && btnEdit) {
    if (mode === 'edit') {
      btnEdit.style.background = '#2563eb';
      btnEdit.style.color = '#ffffff';
      btnEdit.style.fontWeight = '700';
      btnNew.style.background = 'transparent';
      btnNew.style.color = '#475569';
      btnNew.style.fontWeight = '600';
    } else {
      btnNew.style.background = '#2563eb';
      btnNew.style.color = '#ffffff';
      btnNew.style.fontWeight = '700';
      btnEdit.style.background = 'transparent';
      btnEdit.style.color = '#475569';
      btnEdit.style.fontWeight = '600';
    }
  }
}

function updateSanadTrackHeader(track) {
  const badge = document.getElementById('drawerSanadTrackBadge');
  if (!badge) return;

  badge.style.display = 'flex';
  const riwayaEl = document.getElementById('drawerTrackRiwaya');
  if (riwayaEl) riwayaEl.textContent = track.riwayaName || 'الرواية';

  const modeEl = document.getElementById('drawerTrackMode');
  if (modeEl) modeEl.textContent = track.recitationModeName || '';

  const percentEl = document.getElementById('drawerTrackProgress');
  if (percentEl) percentEl.textContent = `${track.progressPercent || 0}%`;

  const formEl = document.getElementById('drawerStartTrackPrompt');
  if (formEl) formEl.style.display = 'none';
}

function showStartTrackPrompt(student) {
  const badge = document.getElementById('drawerSanadTrackBadge');
  if (badge) badge.style.display = 'none';

  const formEl = document.getElementById('drawerStartTrackPrompt');
  if (formEl) formEl.style.display = 'block';
}

// Global helpers for mistake counters (+ / - buttons)
window.changeMistakeCount = function (id, delta) {
  const el = document.getElementById(id);
  if (!el) return;
  let val = parseInt(el.value, 10) || 0;
  val = Math.max(0, val + delta);
  el.value = val;
};

// Global helper for result chip clicks
window.selectSanadResult = function (chip) {
  document
    .querySelectorAll('.sanad-result-chip')
    .forEach((c) => c.classList.remove('is-active'));
  chip.classList.add('is-active');
};

function getNextQuranPosition(surah, ayah) {
  if (typeof QURAN_SURAHS !== 'undefined' && Array.isArray(QURAN_SURAHS)) {
    const sObj = QURAN_SURAHS.find((s) => s.id === surah);
    const maxAyahs = sObj ? sObj.ayahs : 286;
    if (ayah < maxAyahs) {
      return { surah: surah, ayah: ayah + 1 };
    } else if (surah < 114) {
      return { surah: surah + 1, ayah: 1 };
    }
    return { surah: 114, ayah: 6 };
  }
  return { surah: surah, ayah: ayah + 1 };
}
