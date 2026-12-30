// Search, Filter & CSV Export for Admin Students Directory
(function () {
  'use strict';

  const searchInput = document.getElementById('searchInput');
  const classFilter = document.getElementById('classFilter');
  const recordCards = document.querySelectorAll('#studentsGrid .record-card');
  const gridContainer = document.getElementById('studentsGrid');
  const visibleCountSpan = document.getElementById('visibleCount');
  const isArabic = () =>
    document.documentElement.dir === 'rtl' ||
    (document.documentElement.lang && document.documentElement.lang.startsWith('ar'));

  function filterTable() {
    if (!searchInput || !recordCards.length) return;
    const searchTerm = searchInput.value.toLowerCase().trim();
    const selectedOptionText =
      classFilter && classFilter.selectedIndex > 0
        ? classFilter.options[classFilter.selectedIndex].text.toLowerCase().trim()
        : '';
    let visibleCount = 0;

    recordCards.forEach((card) => {
      const firstName = card.dataset.firstname || '';
      const secondName = card.dataset.secondname || '';
      const fullName = `${firstName} ${secondName}`.trim();
      const classes = (card.dataset.classes || '').toLowerCase();
      const cardText = (card.textContent || '').toLowerCase();

      const matchesSearch =
        !searchTerm ||
        fullName.includes(searchTerm) ||
        classes.includes(searchTerm) ||
        cardText.includes(searchTerm);

      const matchesClass =
        !selectedOptionText || classes.includes(selectedOptionText);

      const isVisible = matchesSearch && matchesClass;
      card.style.display = isVisible ? '' : 'none';
      if (isVisible) visibleCount++;
    });

    if (visibleCountSpan) visibleCountSpan.textContent = visibleCount;
    if (visibleCount === 0) showNoResultsMessage();
    else hideNoResultsMessage();
  }

  function showNoResultsMessage() {
    if (!gridContainer) return;
    let noResults = gridContainer.querySelector('.no-results-card');
    if (!noResults) {
      noResults = document.createElement('div');
      noResults.className = 'record-empty no-results-card';
      noResults.innerHTML = isArabic()
        ? `<i class='bx bx-search-alt'></i>
           <h3 class="record-empty-title">لا توجد نتائج مطابقة</h3>
           <p class="text-medium">جرّب تعديل كلمة البحث أو إعادة ضبط الفلاتر.</p>
           <button type="button" class="btn btn-outline btn-sm mt-md" onclick="clearFilters()">
             <i class='bx bx-refresh'></i> مسح البحث
           </button>`
        : `<i class='bx bx-search-alt'></i>
           <h3 class="record-empty-title">No matching students</h3>
           <p class="text-medium">Try adjusting your search query or clearing filters.</p>
           <button type="button" class="btn btn-outline btn-sm mt-md" onclick="clearFilters()">
             <i class='bx bx-refresh'></i> Clear search
           </button>`;
      gridContainer.appendChild(noResults);
    }
    noResults.style.display = '';
  }

  function hideNoResultsMessage() {
    const noResults = gridContainer?.querySelector('.no-results-card');
    if (noResults) noResults.style.display = 'none';
  }

  function clearFilters() {
    if (searchInput) searchInput.value = '';
    filterTable();
  }

  if (searchInput) {
    searchInput.addEventListener('input', filterTable);
  }
  window.clearFilters = clearFilters;

  // CSV Export of currently visible students
  const exportBtn = document.getElementById('exportBtn');
  if (exportBtn) {
    exportBtn.addEventListener('click', function () {
      const visible = Array.from(recordCards).filter((c) => c.style.display !== 'none');
      if (!visible.length) {
        window.AdminUI?.toast(
          isArabic() ? 'لا توجد سجلات ظاهرة للتصدير.' : 'No visible records to export.',
          'warning'
        );
        return;
      }

      const headers = isArabic()
        ? ['الاسم', 'اسم المستخدم', 'رقم الهاتف', 'الحلقات']
        : ['Name', 'Username', 'Phone', 'Classes'];
      const esc = (v) => `"${String(v ?? '').replace(/"/g, '""')}"`;

      const rows = visible.map((card) => {
        const name = card.querySelector('.record-name')?.textContent?.trim() || '';
        const infoVals = card.querySelectorAll('.record-info-value');
        const username = infoVals[0]?.textContent?.trim() || '';
        const phone = infoVals[1]?.textContent?.trim() || '';
        const classes = card.dataset.classes || '';
        return [name, username, phone, classes].map(esc).join(',');
      });

      const csv = '\uFEFF' + [headers.map(esc).join(','), ...rows].join('\r\n');
      const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
      const link = document.createElement('a');
      link.href = URL.createObjectURL(blob);
      link.download = `students-${new Date().toISOString().slice(0, 10)}.csv`;
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      URL.revokeObjectURL(link.href);

      window.AdminUI?.toast(
        isArabic()
          ? `تم تصدير ${visible.length} سجل بنجاح.`
          : `Exported ${visible.length} records successfully.`,
        'success'
      );
    });
  }
})();
