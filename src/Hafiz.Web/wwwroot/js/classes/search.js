// Search, Filter & CSV Export for Admin Classes Directory
(function () {
  'use strict';

  const searchInput = document.getElementById('searchInput');
  const typeFilter = document.getElementById('genderFilter');
  const recordCards = document.querySelectorAll('#classesGrid .record-card');
  const gridContainer = document.getElementById('classesGrid');
  const visibleCountSpan = document.getElementById('visibleCount');
  const isArabic = () =>
    document.documentElement.dir === 'rtl' ||
    (document.documentElement.lang && document.documentElement.lang.startsWith('ar'));

  function filterTable() {
    if (!searchInput || !recordCards.length) return;
    const searchTerm = searchInput.value.toLowerCase().trim();
    const selectedType = (typeFilter?.value || '').toLowerCase();
    let visibleCount = 0;

    recordCards.forEach((card) => {
      const name = card.dataset.name || '';
      const gender = card.dataset.gender || '';
      const cardText = (card.textContent || '').toLowerCase();

      const matchesSearch = !searchTerm || name.includes(searchTerm) || cardText.includes(searchTerm);
      const matchesType = !selectedType || gender.includes(selectedType);

      const isVisible = matchesSearch && matchesType;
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
           <p class="text-medium">لم يتم العثور على حلقات مطابقة لمعايير البحث.</p>
           <button type="button" class="btn btn-outline btn-sm mt-md" onclick="clearFilters()">
             <i class='bx bx-refresh'></i> مسح البحث
           </button>`
        : `<i class='bx bx-search-alt'></i>
           <h3 class="record-empty-title">No matching classes</h3>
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

  if (searchInput) searchInput.addEventListener('input', filterTable);
  window.clearFilters = clearFilters;

  const exportBtn = document.getElementById('exportBtn');
  if (exportBtn) {
    exportBtn.addEventListener('click', function () {
      const visible = Array.from(recordCards).filter((c) => c.style.display !== 'none');
      if (!visible.length) {
        window.AdminUI?.toast(
          isArabic() ? 'لا توجد حلقات ظاهرة للتصدير.' : 'No visible classes to export.',
          'warning'
        );
        return;
      }

      const headers = isArabic()
        ? ['اسم الحلقة', 'المعلمون', 'الأيام', 'الوقت', 'عدد الطلاب']
        : ['Class Name', 'Teachers', 'Days', 'Time', 'Students'];
      const esc = (v) => `"${String(v ?? '').replace(/"/g, '""')}"`;

      const rows = visible.map((card) => {
        const name = card.querySelector('.record-name')?.textContent?.trim() || '';
        const infoRows = card.querySelectorAll('.record-info-row span');
        const teachers = infoRows[0]?.textContent?.trim() || '';
        const days = infoRows[1]?.textContent?.trim() || '';
        const time = infoRows[2]?.textContent?.trim() || '';
        const students = infoRows[3]?.textContent?.trim() || '';
        return [name, teachers, days, time, students].map(esc).join(',');
      });

      const csv = '\uFEFF' + [headers.map(esc).join(','), ...rows].join('\r\n');
      const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
      const link = document.createElement('a');
      link.href = URL.createObjectURL(blob);
      link.download = `classes-${new Date().toISOString().slice(0, 10)}.csv`;
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      URL.revokeObjectURL(link.href);

      window.AdminUI?.toast(
        isArabic()
          ? `تم تصدير ${visible.length} حلقة بنجاح.`
          : `Exported ${visible.length} classes successfully.`,
        'success'
      );
    });
  }
})();
