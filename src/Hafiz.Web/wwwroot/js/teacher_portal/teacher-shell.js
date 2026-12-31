/* ==========================================================================
   Hafiz Teacher Portal — Shell Navigation, Collapsible Rail & Toast Helper
   ========================================================================== */
(function () {
  'use strict';

  const STORAGE_KEY = 'hafiz.teacher.sidebarCollapsed';
  const body = document.body;
  const sidebar = document.getElementById('teacherSidebar');
  const overlay = document.getElementById('teacherSidebarOverlay');
  const menuToggle = document.getElementById('teacherMenuToggle');
  const closeBtn = document.getElementById('teacherSidebarClose');
  const collapseBtn = document.getElementById('teacherSidebarCollapse');
  const expandBtn = document.getElementById('teacherSidebarExpand');

  function isMobileViewport() {
    return window.innerWidth <= 991;
  }

  function openMobileDrawer() {
    if (!sidebar || !overlay) return;
    sidebar.classList.add('is-open');
    overlay.classList.add('is-open');
    overlay.setAttribute('aria-hidden', 'false');
    if (menuToggle) menuToggle.setAttribute('aria-expanded', 'true');
    body.style.overflow = 'hidden';
  }

  function closeMobileDrawer() {
    if (!sidebar || !overlay) return;
    sidebar.classList.remove('is-open');
    overlay.classList.remove('is-open');
    overlay.setAttribute('aria-hidden', 'true');
    if (menuToggle) menuToggle.setAttribute('aria-expanded', 'false');
    body.style.overflow = '';
  }

  function setDesktopCollapsed(collapsed) {
    body.classList.toggle('t-sidebar-collapsed', collapsed);
    try {
      localStorage.setItem(STORAGE_KEY, collapsed ? '1' : '0');
    } catch (_) {
      // Ignore storage errors in restricted contexts
    }
  }

  // Restore saved desktop rail preference
  try {
    if (!isMobileViewport() && localStorage.getItem(STORAGE_KEY) === '1') {
      body.classList.add('t-sidebar-collapsed');
    }
  } catch (_) {
    // Ignore storage errors
  }

  if (menuToggle) {
    menuToggle.addEventListener('click', function () {
      if (sidebar && sidebar.classList.contains('is-open')) {
        closeMobileDrawer();
      } else {
        openMobileDrawer();
      }
    });
  }

  if (closeBtn) {
    closeBtn.addEventListener('click', closeMobileDrawer);
  }

  if (overlay) {
    overlay.addEventListener('click', closeMobileDrawer);
  }

  if (collapseBtn) {
    collapseBtn.addEventListener('click', function () {
      setDesktopCollapsed(true);
    });
  }

  if (expandBtn) {
    expandBtn.addEventListener('click', function () {
      setDesktopCollapsed(false);
    });
  }

  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape' && sidebar && sidebar.classList.contains('is-open')) {
      closeMobileDrawer();
    }
  });

  window.addEventListener('resize', function () {
    if (!isMobileViewport() && sidebar && sidebar.classList.contains('is-open')) {
      closeMobileDrawer();
    }
  });

  // Auto-dismiss layout toast notifications
  setTimeout(function () {
    document.querySelectorAll('.toast-notification').forEach(function (toast) {
      toast.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
      toast.style.opacity = '0';
      toast.style.transform = 'translateY(-8px)';
      setTimeout(function () {
        toast.remove();
      }, 320);
    });
  }, 4500);
})();
