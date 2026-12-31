/* ==========================================================================
   Hafiz Home Page — Accessible Role Portal Switcher
   ========================================================================== */

(function () {
  'use strict';

  function initRoleTabs() {
    const tablist = document.querySelector('[data-role-tablist]');
    if (!tablist) return;

    const tabs = Array.from(tablist.querySelectorAll('[data-role-tab]'));
    const panels = Array.from(document.querySelectorAll('[data-role-panel]'));

    const activate = (targetKey, focusTab) => {
      tabs.forEach((tab) => {
        const isActive = tab.getAttribute('data-role-tab') === targetKey;
        tab.setAttribute('aria-selected', isActive ? 'true' : 'false');
        tab.tabIndex = isActive ? 0 : -1;
        if (isActive && focusTab) {
          tab.focus();
        }
      });

      panels.forEach((panel) => {
        const isMatch = panel.getAttribute('data-role-panel') === targetKey;
        panel.classList.toggle('is-active', isMatch);
        panel.hidden = !isMatch;
      });
    };

    tabs.forEach((tab, index) => {
      tab.addEventListener('click', () => {
        activate(tab.getAttribute('data-role-tab'), false);
      });

      tab.addEventListener('keydown', (event) => {
        const isRtl = document.documentElement.dir === 'rtl';
        let nextIndex = null;

        if (event.key === 'ArrowRight') {
          nextIndex = isRtl
            ? (index - 1 + tabs.length) % tabs.length
            : (index + 1) % tabs.length;
        } else if (event.key === 'ArrowLeft') {
          nextIndex = isRtl
            ? (index + 1) % tabs.length
            : (index - 1 + tabs.length) % tabs.length;
        } else if (event.key === 'Home') {
          nextIndex = 0;
        } else if (event.key === 'End') {
          nextIndex = tabs.length - 1;
        }

        if (nextIndex !== null) {
          event.preventDefault();
          activate(tabs[nextIndex].getAttribute('data-role-tab'), true);
        }
      });
    });
  }

  document.addEventListener('DOMContentLoaded', initRoleTabs);
})();
