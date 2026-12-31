/**
 * ============================================================================
 * Wird Drawer - Navigation & Drawer UI Lifecycle Controller
 * ============================================================================
 * Handles drawer visibility, lifecycle transitions, loading student context,
 * and initializing the drawer on DOM Ready.
 * ============================================================================
 */

let _wirdDrawerOpenTimer = null;
let _wirdDrawerCloseTimer = null;

function openWirdDrawer() {
  const drawer = document.getElementById('drawerPanel');
  const backdrop = document.getElementById('drawerBackdrop');
  if (!drawer || !backdrop) return;

  if (_wirdDrawerOpenTimer) {
    clearTimeout(_wirdDrawerOpenTimer);
    _wirdDrawerOpenTimer = null;
  }
  if (_wirdDrawerCloseTimer) {
    clearTimeout(_wirdDrawerCloseTimer);
    _wirdDrawerCloseTimer = null;
  }

  if (
    window.selectedStudentIndex === undefined ||
    window.selectedStudentIndex === null ||
    window.selectedStudentIndex < 0
  ) {
    window.selectedStudentIndex = 0;
  }

  const isAlreadyOpen =
    drawer.classList.contains('active') || drawer.classList.contains('is-open');
  const student = window.classStudents?.[window.selectedStudentIndex];

  // Render header immediately (< 0.5ms — zero layout thrash)
  if (student && typeof renderDrawerStudentHeader === 'function') {
    renderDrawerStudentHeader(student, window.selectedStudentIndex);
  }

  if (isAlreadyOpen) {
    // If drawer is already open, load student fields directly without animation delay
    loadStudentIntoDrawer(window.selectedStudentIndex);
    return;
  }

  // Kick off database context fetch IMMEDIATELY in parallel with the opening glide.
  // It only populates in-memory JS state while the drawer animates (ZERO DOM work mid-animation!).
  if (
    student &&
    !student.isContextLoaded &&
    typeof ensureStudentContextLoaded === 'function'
  ) {
    ensureStudentContextLoaded(student).catch((err) =>
      console.warn('Background context load error:', err),
    );
  }

  // Trigger pure GPU-composited slide/scale & backdrop fade on the very next frame.
  // Keeping body.style.overflow & field rendering out of this frame guarantees low INP (< 50ms)
  // and a silky-smooth, eye-comfortable 60fps opening transition.
  requestAnimationFrame(() => {
    drawer.classList.add('is-open', 'active', 'mobile-open');
    backdrop.classList.add('is-open', 'active');
  });

  // After the opening animation settles (~250ms), lock scroll and hydrate card fields (< 2ms).
  // By this point, fast localhost/LAN DB context is usually already resolved in memory!
  _wirdDrawerOpenTimer = setTimeout(() => {
    _wirdDrawerOpenTimer = null;
    if (
      drawer.classList.contains('is-open') ||
      drawer.classList.contains('active')
    ) {
      document.body.style.overflow = 'hidden';
      loadStudentIntoDrawer(window.selectedStudentIndex);
    }
  }, 250);
}

function closeWirdDrawer() {
  const drawer = document.getElementById('drawerPanel');
  const backdrop = document.getElementById('drawerBackdrop');
  if (!drawer) return;

  if (_wirdDrawerOpenTimer) {
    clearTimeout(_wirdDrawerOpenTimer);
    _wirdDrawerOpenTimer = null;
  }
  if (_wirdDrawerCloseTimer) {
    clearTimeout(_wirdDrawerCloseTimer);
    _wirdDrawerCloseTimer = null;
  }

  requestAnimationFrame(() => {
    drawer.classList.remove('is-open', 'active', 'mobile-open');
    if (backdrop) backdrop.classList.remove('is-open', 'active');
  });

  // Defer restoring body scroll until closing glide finishes (280ms)
  _wirdDrawerCloseTimer = setTimeout(() => {
    _wirdDrawerCloseTimer = null;
    if (
      !drawer.classList.contains('active') &&
      !drawer.classList.contains('is-open')
    ) {
      document.body.style.overflow = '';
    }
  }, 280);
}

function closeWirdModal() {
  closeWirdDrawer();
}

function openWirdModal(studentId, studentName) {
  if (!window.classStudents || window.classStudents.length === 0) {
    if (
      Array.isArray(window.allClassStudents) &&
      window.allClassStudents.length > 0
    ) {
      window.classStudents = window.allClassStudents.map((s) =>
        createStudentState(s.id, s.name, s.initials, s.level),
      );
    }
  }

  if (!studentId) {
    // If called without studentId (e.g. from empty state button), open first student if available
    window.selectedStudentIndex = 0;
    openWirdDrawer();
    return;
  }

  let index = window.classStudents
    ? window.classStudents.findIndex((s) => String(s.id).toLowerCase() === String(studentId).toLowerCase())
    : -1;

  if (index === -1) {
    if (typeof createStudentState === 'function') {
      const newStudent = createStudentState(studentId, studentName);
      window.classStudents = window.classStudents || [];
      window.classStudents.push(newStudent);
      index = window.classStudents.length - 1;
    }
  }

  window.selectedStudentIndex = index >= 0 ? index : 0;
  openWirdDrawer();
}

function loadStudentIntoDrawer(index) {
  if (
    !window.classStudents ||
    index < 0 ||
    index >= window.classStudents.length
  )
    return;
  const student = window.classStudents[index];

  // Update header in case it wasn't rendered yet
  if (typeof renderDrawerStudentHeader === 'function') {
    renderDrawerStudentHeader(student, index);
  }

  // Populate cards state into DOM synchronously with dirty checking
  if (typeof renderStudentWirdsFields === 'function') {
    renderStudentWirdsFields(student);
  }

  const prevBtn = document.getElementById('drawerPrevBtn');
  if (prevBtn) {
    const isFirst = index === 0;
    prevBtn.disabled = isFirst;
    prevBtn.classList.toggle('is-disabled', isFirst);
  }

  const nextBtnText = document.getElementById('drawerNextBtnText');
  if (nextBtnText) {
    const targetText =
      index === window.classStudents.length - 1
        ? '🎉 حفظ وإنهاء الحلقة'
        : 'حفظ والتالي';
    if (nextBtnText.textContent !== targetText)
      nextBtnText.textContent = targetText;
  }

  // Auto-fetch student complete database context (plan, last wirds, today wirds)
  if (
    typeof ensureStudentContextLoaded === 'function' &&
    !student.isContextLoaded
  ) {
    ensureStudentContextLoaded(student)
      .then(() => {
        // Only update fields if this student is still the currently selected one
        if (
          window.classStudents[window.selectedStudentIndex]?.id === student.id
        ) {
          if (typeof renderStudentWirdsFields === 'function') {
            renderStudentWirdsFields(student);
          }
        }
      })
      .catch((err) => console.warn('Background context load error:', err));
  }
}

function initWirdDrawerLifecycle() {
  if (typeof initializeClassStudents === 'function') {
    initializeClassStudents();
  }
  if (typeof setupDrawerKeyboardEvents === 'function') {
    setupDrawerKeyboardEvents();
  }
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', initWirdDrawerLifecycle);
} else {
  initWirdDrawerLifecycle();
}
