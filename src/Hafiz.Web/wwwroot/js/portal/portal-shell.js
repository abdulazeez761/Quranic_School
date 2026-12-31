/* ==========================================================================
   Hafiz Student & Parent Portals — Shell Navigation, Collapsible Rail & Toast
   Low-INP: defers body scroll lock until after mobile drawer glide settles.
   ========================================================================== */
(function () {
  'use strict';

  const body = document.body;
  const portalKey = body.getAttribute('data-portal') || 'portal';
  const STORAGE_KEY = `hafiz.${portalKey}.sidebarCollapsed`;

  const sidebar = document.getElementById('portalSidebar');
  const overlay = document.getElementById('portalSidebarOverlay');
  const menuToggle = document.getElementById('portalMenuToggle');
  const closeBtn = document.getElementById('portalSidebarClose');
  const collapseBtn = document.getElementById('portalSidebarCollapse');
  const expandBtn = document.getElementById('portalSidebarExpand');

  let drawerScrollTimer = null;

  function isMobileViewport() {
    return window.innerWidth <= 991;
  }

  function openMobileDrawer() {
    if (!sidebar || !overlay) return;
    if (drawerScrollTimer) {
      clearTimeout(drawerScrollTimer);
      drawerScrollTimer = null;
    }
    requestAnimationFrame(function () {
      sidebar.classList.add('is-open');
      overlay.classList.add('is-open');
      overlay.setAttribute('aria-hidden', 'false');
      if (menuToggle) menuToggle.setAttribute('aria-expanded', 'true');
    });
    drawerScrollTimer = setTimeout(function () {
      if (sidebar.classList.contains('is-open')) {
        body.style.overflow = 'hidden';
      }
    }, 260);
  }

  function closeMobileDrawer() {
    if (!sidebar || !overlay) return;
    if (drawerScrollTimer) {
      clearTimeout(drawerScrollTimer);
      drawerScrollTimer = null;
    }
    requestAnimationFrame(function () {
      sidebar.classList.remove('is-open');
      overlay.classList.remove('is-open');
      overlay.setAttribute('aria-hidden', 'true');
      if (menuToggle) menuToggle.setAttribute('aria-expanded', 'false');
    });
    drawerScrollTimer = setTimeout(function () {
      if (!sidebar.classList.contains('is-open')) {
        body.style.overflow = '';
      }
    }, 260);
  }

  function setDesktopCollapsed(collapsed) {
    body.classList.toggle('p-sidebar-collapsed', collapsed);
    try {
      localStorage.setItem(STORAGE_KEY, collapsed ? '1' : '0');
    } catch (_) {
      // Ignore storage errors in restricted contexts
    }
  }

  // Restore saved desktop rail preference
  try {
    if (!isMobileViewport() && localStorage.getItem(STORAGE_KEY) === '1') {
      body.classList.add('p-sidebar-collapsed');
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

  if (closeBtn) closeBtn.addEventListener('click', closeMobileDrawer);
  if (overlay) overlay.addEventListener('click', closeMobileDrawer);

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

  // Auto-dismiss layout toast notifications smoothly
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
