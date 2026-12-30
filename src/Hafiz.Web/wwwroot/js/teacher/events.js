function attachEventListeners() {
  // Attendance radio buttons
  const checkboxes = document.querySelectorAll('.attendance-checkbox');
  checkboxes.forEach((cb) => {
    cb.addEventListener('change', function () {
      if (!this.checked) return;

      const row = this.closest('tr');
      const teacherId = this.dataset.teacherId;
      const status = this.dataset.status;
      const hoursInput = row.querySelector('.hours-input');
      const hours = parseFloat(hoursInput?.value || 0);

      // Update row class
      row.className = 'has-attendance';
      const statusClass = this.classList.contains('status-present')
        ? 'status-present'
        : this.classList.contains('status-late')
          ? 'status-late'
          : this.classList.contains('status-absent')
            ? 'status-absent'
            : 'status-excuse';
      row.classList.add(statusClass);

      // Update hours display
      const hoursDisplay = row.querySelector('td:nth-child(2) .fs-xs');
      if (hours > 0) {
        if (hoursDisplay) {
          hoursDisplay.textContent = `${hours} ساعة`;
        } else {
          const nameDiv = row.querySelector('td:nth-child(2) > div > div');
          if (nameDiv) {
            nameDiv.innerHTML += `<div class="fs-xs text-medium">${hours} ساعة</div>`;
          }
        }
      }

      // Save attendance
      saveAttendance(teacherId, status, hours);
    });
  });

  // Hours input with debounce
  const hoursInputs = document.querySelectorAll('.hours-input');
  hoursInputs.forEach((input) => {
    let timeout;

    input.addEventListener('input', function (e) {
      clearTimeout(timeout);
      const inputEl = e.target;
      const teacherId = this.dataset.teacherId;
      const hours = parseFloat(this.value) || 0;

      // Validate input
      if (hours < 0) {
        this.value = 0;
        showSaveIndicator('✗ الساعات يجب أن تكون أكبر من 0', 'error');
        return;
      }

      if (hours > 24) {
        this.value = 24;
        showSaveIndicator('✗ الساعات يجب ألا تتجاوز 24', 'error');
        return;
      }

      // Update data attribute
      inputEl.dataset.hours = hours;

      // Update hours display
      const row = this.closest('tr');
      const nameCell = row.querySelector('td:nth-child(2)');
      let hoursDisplay = nameCell.querySelector('.fs-xs');

      if (hours > 0) {
        if (hoursDisplay) {
          hoursDisplay.textContent = `${hours} ساعة`;
        } else {
          const nameDiv = nameCell.querySelector('div > div');
          if (nameDiv) {
            nameDiv.innerHTML += `<div class="fs-xs text-medium">${hours} ساعة</div>`;
          }
        }
      } else {
        if (hoursDisplay) {
          hoursDisplay.remove();
        }
      }

      // Debounced save
      timeout = setTimeout(() => {
        const checkedBox = row.querySelector('.attendance-checkbox:checked');
        const status = checkedBox ? checkedBox.dataset.status : 'none';
        saveAttendance(teacherId, status, hours);
      }, 1000);
    });

    input.addEventListener('blur', function () {
      updateStatistics();
    });
  });
}

// ===================================
// Page Event Handlers
// ===================================

// Class selection change
$(document).ready(function () {
  $('#classSession').on('select2:select', async function (e) {
    const classId = e.params.data.id;
    await getTeachers(classId);
  });
});



// Search functionality
const teacherSearch = document.getElementById('teacherSearch');
if (teacherSearch) {
  teacherSearch.addEventListener('input', function () {
    const searchTerm = this.value.toLowerCase();
    const rows = document.querySelectorAll('#teacherTable tr');
    let visibleCount = 0;

    rows.forEach((row) => {
      const teacherName = row
        .querySelector('td:nth-child(2)')
        ?.textContent.toLowerCase();
      if (teacherName) {
        const isVisible = teacherName.includes(searchTerm);
        row.style.display = isVisible ? '' : 'none';
        if (isVisible) visibleCount++;
      }
    });

    // Update count
    const totalEl = document.getElementById('totalTeachers');
    if (totalEl) {
      if (!totalEl.dataset.original) {
        totalEl.dataset.original = totalEl.textContent;
      }
      totalEl.textContent = searchTerm
        ? visibleCount
        : totalEl.dataset.original;
    }
  });
}

// Initialize
attachEventListeners();
updateStatistics();

// ===================================
// Quick Bulk Actions & Real CSV Export
// ===================================
(function initTeacherAttendanceActions() {
  const isArabic = () =>
    document.documentElement.dir === 'rtl' ||
    (document.documentElement.lang || '').toLowerCase().startsWith('ar');

  const markAllBtn = document.getElementById('markAllPresentBtn');
  if (markAllBtn) {
    markAllBtn.addEventListener('click', async function () {
      const visibleRows = Array.from(
        document.querySelectorAll('#teacherTable tr[data-teacher-id]')
      ).filter((r) => r.style.display !== 'none');

      if (!visibleRows.length) return;

      const ar = isArabic();
      const targetRadios = visibleRows
        .map((r) => r.querySelector('.attendance-checkbox.status-present'))
        .filter((rb) => rb && !rb.checked);

      if (!targetRadios.length) {
        if (window.AdminUI) {
          window.AdminUI.toast(
            ar ? 'جميع المعلمين الظاهرين محددون كحاضرين بالفعل.' : 'All visible teachers are already marked present.',
            'info'
          );
        }
        return;
      }

      markAllBtn.disabled = true;
      for (const radio of targetRadios) {
        radio.checked = true;
        radio.dispatchEvent(new Event('change', { bubbles: true }));
      }
      markAllBtn.disabled = false;
      updateStatistics();

      if (window.AdminUI) {
        window.AdminUI.toast(
          ar ? `تم تحديد ${targetRadios.length} معلم كحاضر وحفظ السجل.` : `Marked ${targetRadios.length} teachers present.`,
          'success'
        );
      }
    });
  }

  const saveAllBtn = document.getElementById('saveAllBtn');
  if (saveAllBtn) {
    saveAllBtn.addEventListener('click', async function () {
      const ar = isArabic();
      const rows = Array.from(
        document.querySelectorAll('#teacherTable tr[data-teacher-id]')
      );
      const checkedRows = rows.filter((r) =>
        r.querySelector('.attendance-checkbox:checked')
      );

      if (!checkedRows.length) {
        if (window.AdminUI) {
          window.AdminUI.toast(
            ar ? 'يرجى تحديد حالة حضور لمعلم واحد على الأقل قبل الحفظ.' : 'Select attendance status for at least one teacher first.',
            'warning'
          );
        }
        return;
      }

      const originalHtml = saveAllBtn.innerHTML;
      saveAllBtn.disabled = true;
      saveAllBtn.innerHTML = `<i class='bx bx-loader-alt bx-spin'></i><span>${ar ? 'جارٍ الحفظ...' : 'Saving...'}</span>`;

      try {
        for (const row of checkedRows) {
          const cb = row.querySelector('.attendance-checkbox:checked');
          const teacherId = cb.dataset.teacherId;
          const status = cb.dataset.status;
          const hours = parseFloat(row.querySelector('.hours-input')?.value || '0') || 0;
          await saveAttendance(teacherId, status, hours);
        }
        if (window.AdminUI) {
          window.AdminUI.toast(
            ar ? `تم حفظ حضور ${checkedRows.length} معلم بنجاح.` : `Saved attendance for ${checkedRows.length} teachers.`,
            'success'
          );
        }
      } finally {
        saveAllBtn.disabled = false;
        saveAllBtn.innerHTML = originalHtml;
      }
    });
  }

  const exportBtn = document.getElementById('exportBtn');
  if (exportBtn) {
    exportBtn.addEventListener('click', function () {
      const ar = isArabic();
      const rows = Array.from(
        document.querySelectorAll('#teacherTable tr[data-teacher-id]')
      ).filter((r) => r.style.display !== 'none');

      if (!rows.length) {
        if (window.AdminUI) {
          window.AdminUI.toast(
            ar ? 'لا توجد بيانات لتصديرها.' : 'No attendance data to export.',
            'warning'
          );
        }
        return;
      }

      const dateVal = document.getElementById('attendanceDate')?.value || '';
      const classSelect = document.getElementById('classSession');
      const classLabel = classSelect?.options[classSelect.selectedIndex]?.text?.trim() || '';
      const statusNames = ar
        ? { '0': 'حاضر', '1': 'متأخر', '2': 'غائب', '3': 'بعذر' }
        : { '0': 'Present', '1': 'Late', '2': 'Absent', '3': 'Excused' };

      const escapeCsv = (val) => {
        const s = String(val ?? '').replace(/\r?\n/g, ' ').trim();
        return `"${s.replace(/"/g, '""')}"`;
      };

      const headers = ar
        ? ['التاريخ', 'الحلقة', 'المعلم', 'الحالة', 'ساعات العمل']
        : ['Date', 'Class', 'Teacher', 'Status', 'Working Hours'];

      const csvLines = [headers.map(escapeCsv).join(',')];

      rows.forEach((row) => {
        const name = row.querySelector('td:nth-child(2) .fw-medium')?.textContent?.trim() || '';
        const checked = row.querySelector('.attendance-checkbox:checked');
        const statusText = checked
          ? statusNames[checked.dataset.status] || ''
          : ar ? 'غير مسجل' : 'Not recorded';
        const hours = row.querySelector('.hours-input')?.value || '0';
        csvLines.push([dateVal, classLabel, name, statusText, hours].map(escapeCsv).join(','));
      });

      const blob = new Blob(['\uFEFF' + csvLines.join('\r\n')], {
        type: 'text/csv;charset=utf-8;',
      });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `teacher-attendance-${dateVal || 'report'}.csv`;
      document.body.appendChild(a);
      a.click();
      a.remove();
      URL.revokeObjectURL(url);

      if (window.AdminUI) {
        window.AdminUI.toast(
          ar ? `تم تصدير سجل حضور ${rows.length} معلم بنجاح.` : `Exported attendance for ${rows.length} teachers.`,
          'success'
        );
      }
    });
  }
})();
