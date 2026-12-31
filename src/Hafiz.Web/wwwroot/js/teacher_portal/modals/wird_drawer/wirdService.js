async function saveDrawerWirds(shouldClose = false) {
  const student = window.classStudents[window.selectedStudentIndex];
  if (!student) return false;

  // Collect DOM input values into student state before saving
  Object.keys(window.WIRD_TYPE_CONFIG).forEach((typeKey) => {
    const wird = student.wirds[typeKey];
    if (!wird) return;

    const amountInput = document.getElementById(`amount-${typeKey}`);
    if (amountInput) {
      const rawVal = amountInput.value.trim();
      wird.amount = rawVal !== '' && !isNaN(rawVal) && Number(rawVal) > 0 ? parseFloat(rawVal) : null;
    }

    const fromSurah = document.getElementById(`fromSurah-${typeKey}`);
    if (fromSurah) {
      const val = parseInt(fromSurah.value, 10);
      wird.fromSurah = !isNaN(val) && val > 0 ? val : null;
    }

    const fromAyah = document.getElementById(`fromAyah-${typeKey}`);
    if (fromAyah) {
      const val = fromAyah.value.trim();
      wird.fromAyah = val.length > 0 ? val : null;
    }

    const toSurah = document.getElementById(`toSurah-${typeKey}`);
    if (toSurah) {
      const val = parseInt(toSurah.value, 10);
      wird.toSurah = !isNaN(val) && val > 0 ? val : null;
    }

    const toAyah = document.getElementById(`toAyah-${typeKey}`);
    if (toAyah) {
      const val = parseInt(toAyah.value.trim(), 10);
      wird.toAyah = !isNaN(val) && val > 0 ? val : null;
    }

    const noteInput = document.getElementById(`note-${typeKey}`);
    if (noteInput) {
      const val = noteInput.value.trim();
      wird.note = val.length > 0 ? val : null;
    }

    const upcomingToggle = document.getElementById(`isUpcoming-${typeKey}`);
    if (upcomingToggle) wird.isUpcoming = upcomingToggle.checked;

    if (typeof syncExtraRangesFromDom === 'function') {
      syncExtraRangesFromDom(typeKey);
    }
  });

  const classIdVal = document.getElementById('ClassId')?.value?.trim();
  // Ensure valid GUID format (36 chars) or null
  const classId = classIdVal && classIdVal.length === 36 ? classIdVal : null;

  const wirdsList = [];

  Object.keys(window.WIRD_TYPE_CONFIG).forEach((typeKey) => {
    const w = student.wirds[typeKey];
    if (!w || !w.active) return;

    const hasAmount = w.amount !== null && w.amount !== undefined && !isNaN(w.amount) && Number(w.amount) > 0;
    const hasAyahs = (w.fromAyah !== null && w.fromAyah !== undefined && w.fromAyah !== '') ||
                     (w.toAyah !== null && w.toAyah !== undefined && !isNaN(w.toAyah));
    const hasStatus = w.status !== null && w.status !== undefined && parseInt(w.status, 10) > 0;
    const hasNote = w.note !== null && w.note !== undefined && w.note.length > 0;
    const isUpcoming = !!w.isUpcoming;

    const sharedStatus = isUpcoming ? 0 : (parseInt(w.status, 10) || 0);
    const sharedNote = w.note || null;
    const extrasList = Array.isArray(w.extraRanges) ? w.extraRanges : [];
    const filledExtras = extrasList.filter((ex) => {
      const exHasAmount = ex.amount !== '' && ex.amount !== null && ex.amount !== undefined && !isNaN(ex.amount) && Number(ex.amount) > 0;
      const exHasSurah = (ex.fromSurah && Number(ex.fromSurah) > 0) || (ex.toSurah && Number(ex.toSurah) > 0);
      const exHasAyahs = (ex.fromAyah !== null && ex.fromAyah !== undefined && String(ex.fromAyah).trim() !== '') ||
                         (ex.toAyah !== null && ex.toAyah !== undefined && String(ex.toAyah).trim() !== '' && !isNaN(ex.toAyah));
      return exHasAmount || exHasSurah || exHasAyahs;
    });

    // Only include cards that have actual content, extra ranges, or are explicitly scheduled as upcoming
    if (!hasAmount && !hasAyahs && !hasStatus && !hasNote && !isUpcoming && filledExtras.length === 0) {
      return;
    }

    const amountUnit = (w.amountUnit !== null && w.amountUnit !== undefined && !isNaN(w.amountUnit))
      ? parseInt(w.amountUnit, 10)
      : 0;

    const equivPages = (amountUnit === 1 && w.equivalentPages !== null && w.equivalentPages !== undefined && !isNaN(w.equivalentPages))
      ? parseFloat(w.equivalentPages)
      : null;

    // Include primary range if it has content (or if no filled extras exist so status/note/upcoming still saves)
    const primaryHasRangeData = hasAmount || hasAyahs || (w.fromSurah && Number(w.fromSurah) > 1) || (w.toSurah && Number(w.toSurah) > 1);
    if (primaryHasRangeData || filledExtras.length === 0) {
      const wirdItem = {
        Type: window.WIRD_TYPE_CONFIG[typeKey].typeCode,
        Amount: hasAmount ? Number(w.amount) : null,
        AmountUnit: amountUnit,
        EquivalentPages: equivPages,
        FromSurah: w.fromSurah || null,
        FromAyah: w.fromAyah || null,
        ToSurah: w.toSurah || null,
        ToAyah: w.toAyah || null,
        Status: sharedStatus,
        Note: sharedNote,
        IsUpcoming: isUpcoming,
      };

      if (typeof window.WIRD_DRAWER_HOOKS?.collectExtra === 'function') {
        const extras = window.WIRD_DRAWER_HOOKS.collectExtra(typeKey, w);
        if (extras && typeof extras === 'object') {
          Object.assign(wirdItem, extras);
        }
      }

      wirdsList.push(wirdItem);
    }

    // Include each additional location/range under the same wird type, sharing the exact same evaluation, note, and upcoming status
    filledExtras.forEach((ex) => {
      const exHasAmount = ex.amount !== '' && ex.amount !== null && ex.amount !== undefined && !isNaN(ex.amount) && Number(ex.amount) > 0;
      const exUnit = (ex.amountUnit !== null && ex.amountUnit !== undefined && !isNaN(ex.amountUnit))
        ? parseInt(ex.amountUnit, 10)
        : amountUnit;
      const exEquivPages = (exUnit === 1 && ex.equivalentPages !== null && ex.equivalentPages !== undefined && !isNaN(ex.equivalentPages))
        ? parseFloat(ex.equivalentPages)
        : null;
      const exFromSurah = parseInt(ex.fromSurah, 10);
      const exToSurah = parseInt(ex.toSurah, 10);
      const exToAyah = parseInt(ex.toAyah, 10);

      const extraItem = {
        Type: window.WIRD_TYPE_CONFIG[typeKey].typeCode,
        Amount: exHasAmount ? Number(ex.amount) : null,
        AmountUnit: exUnit,
        EquivalentPages: exEquivPages,
        FromSurah: !isNaN(exFromSurah) && exFromSurah > 0 ? exFromSurah : null,
        FromAyah: ex.fromAyah && String(ex.fromAyah).trim() !== '' ? String(ex.fromAyah).trim() : null,
        ToSurah: !isNaN(exToSurah) && exToSurah > 0 ? exToSurah : null,
        ToAyah: !isNaN(exToAyah) && exToAyah > 0 ? exToAyah : null,
        Status: sharedStatus,
        Note: sharedNote,
        IsUpcoming: isUpcoming,
      };

      if (typeof window.WIRD_DRAWER_HOOKS?.collectExtra === 'function') {
        const extras = window.WIRD_DRAWER_HOOKS.collectExtra(typeKey, w);
        if (extras && typeof extras === 'object') {
          Object.assign(extraItem, extras);
        }
      }

      wirdsList.push(extraItem);
    });
  });

  if (wirdsList.length === 0) {
    showDrawerToast('يرجى تحديد مقدار الورد أو نطاق الآيات قبل الحفظ.', 'warning');
    return false;
  }

  // Construct payload matching AssignWirdsBatchDto exactly
  const payload = {
    StudentId: student.id,
    ClassId: classId,
    AssignedDate: new Date().toISOString(),
    Wirds: wirdsList,
  };

  const batchInput = document.getElementById('BatchPayloadJson');
  if (batchInput) batchInput.value = JSON.stringify(payload);

  const saveBtn = document.getElementById('drawerSaveBtn');
  let originalSaveBtnHtml = '';
  if (shouldClose && saveBtn) {
    if (saveBtn.disabled) return false;
    saveBtn.disabled = true;
    originalSaveBtnHtml = saveBtn.innerHTML;
    saveBtn.innerHTML = "<i class='bx bx-loader-alt bx-spin'></i> جاري الحفظ...";
  }

  let success = false;
  try {
    success = await sendWirdsPayloadToBackend(payload);
    if (success) {
      // Invalidate student context cache so fresh data from DB is retrieved if needed
      if (window.studentContextCache && window.studentContextCache[student.id]) {
        delete window.studentContextCache[student.id];
      }
      showDrawerToast(`✔️ تم حفظ أوراد الطالب (${student.name}) بنجاح!`, 'success');
      
      // Update DOM row immediately in real-time
      if (typeof updateStudentRowStatusOptimistically === 'function') {
        updateStudentRowStatusOptimistically(student.id, wirdsList.length);
      }

      if (shouldClose && typeof closeWirdDrawer === 'function') {
        closeWirdDrawer();
        setTimeout(() => { window.location.reload(); }, 1000);
      }
    }
  } finally {
    if (shouldClose && saveBtn) {
      saveBtn.disabled = false;
      saveBtn.innerHTML = originalSaveBtnHtml || "<i class='bx bx-check'></i> حفظ فقط";
    }
  }

  return success;
}

async function sendWirdsPayloadToBackend(payload) {
  if (!payload || !payload.Wirds || payload.Wirds.length === 0) return false;

  try {
    const tokenEl = document.querySelector(
      'input[name="__RequestVerificationToken"]',
    );
    const headers = {
      'Content-Type': 'application/json',
      'X-Requested-With': 'XMLHttpRequest',
    };

    // ASP.NET Antiforgery token via header (Standard for JSON POSTs)
    if (tokenEl && tokenEl.value) {
      headers['RequestVerificationToken'] = tokenEl.value;
    }

    const saveUrl = window.WIRD_DRAWER_ENDPOINTS?.save ?? '/Teacher/Student/AssignWirdsBatch';
    const response = await fetch(saveUrl, {
      method: 'POST',
      headers: headers,
      body: JSON.stringify(payload),
    });

    if (!response.ok) {
      let errorMsg = 'حدث خطأ أثناء حفظ الأوراد.';
      try {
        const errorData = await response.json();
        if (errorData && errorData.message) {
          errorMsg = errorData.message;
        }
      } catch (e) {
        const errorText = await response.text();
        if (errorText) errorMsg = errorText;
      }
      console.error('Backend returned an error:', response.status, errorMsg);
      showDrawerToast(`❌ ${errorMsg}`, 'error');
      return false;
    }
    return true;
  } catch (err) {
    console.warn('Asynchronous wird saving failed:', err);
    showDrawerToast('تعذر الاتصال بالسيرفر لحفظ الأوراد.', 'error');
    return false;
  }
}
// Wherever showDrawerToast is declared (or inside wirdService.js):
window.showDrawerToast = function showDrawerToast(message, type = 'success') {
  let container = document.getElementById('drawerToastContainer');
  if (!container) {
    container = document.createElement('div');
    container.id = 'drawerToastContainer';
    container.className = 'drawer-toast-container toast-container';
    document.body.appendChild(container);
  } else {
    container.classList.add('drawer-toast-container');
    if (container.parentElement !== document.body) {
      document.body.appendChild(container);
    }
  }

  const toast = document.createElement('div');
  toast.className = `drawer-toast toast toast-${type}`;
  toast.title = 'انقر للإغلاق السريع';
  toast.onclick = function () {
    toast.classList.remove('show');
    setTimeout(() => toast.remove(), 200);
  };

  const icon =
    type === 'success'
      ? 'bx-check-circle'
      : type === 'info'
        ? 'bxs-star'
        : 'bx-info-circle';
  toast.innerHTML = `<i class='bx ${icon}'></i><span>${message}</span><i class='bx bx-x drawer-toast-close' title="إغلاق"></i>`;

  container.appendChild(toast);
  setTimeout(() => toast.classList.add('show'), 10);
  setTimeout(() => {
    if (toast.parentElement) {
      toast.classList.remove('show');
      setTimeout(() => toast.remove(), 250);
    }
  }, 2400);
};

window.updateStudentRowStatusOptimistically = function updateStudentRowStatusOptimistically(studentId, count) {
  if (!studentId) return;
  const rows = document.querySelectorAll(`[data-id="${studentId}"]`);
  rows.forEach((row) => {
    row.dataset.todayRecorded = 'true';
    row.dataset.active = 'true';

    // Find the status pill in the row/card
    const pill = row.querySelector('.record-status-pill');
    if (pill) {
      pill.className = 'record-status-pill status-recorded-today';
      pill.title = `تم تسجيل ${count || 1} أوراد لهذا الطالب اليوم`;
      pill.innerHTML = `<i class='bx bx-check-circle'></i> ${count || 1} مسجلة اليوم`;
    }
  });
};
