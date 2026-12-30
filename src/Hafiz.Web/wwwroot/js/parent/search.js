// Search & CSV Export for Admin Parents Directory
(function () {
  'use strict';

  const searchInput = document.getElementById('searchInput');
  const recordCards = document.querySelectorAll('#parentsGrid .record-card');
  const gridContainer = document.getElementById('parentsGrid');
  const visibleCountSpan = document.getElementById('visibleCount');
  const isArabic = () =>
    document.documentElement.dir === 'rtl' ||
    (document.documentElement.lang && document.documentElement.lang.startsWith('ar'));

  function filterTable() {
    if (!searchInput || !recordCards.length) return;
    const searchTerm = searchInput.value.toLowerCase().trim();
    let visibleCount = 0;

    recordCards.forEach((card) => {
      const firstName = card.dataset.firstname || '';
      const secondName = card.dataset.secondname || '';
      const fullName = `${firstName} ${secondName}`.trim();
      const username = card.dataset.username || '';
      const cardText = (card.textContent || '').toLowerCase();

      const matchesSearch =
        !searchTerm ||
        fullName.includes(searchTerm) ||
        username.includes(searchTerm) ||
        cardText.includes(searchTerm);

      card.style.display = matchesSearch ? '' : 'none';
      if (matchesSearch) visibleCount++;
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
           <p class="text-medium">لم يتم العثور على أولياء أمور يطابقون معايير البحث.</p>
           <button type="button" class="btn btn-outline btn-sm mt-md" onclick="clearFilters()">
             <i class='bx bx-refresh'></i> مسح البحث
           </button>`
        : `<i class='bx bx-search-alt'></i>
           <h3 class="record-empty-title">No matching parents</h3>
           <p class="text-medium">Try adjusting your search query.</p>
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
          isArabic() ? 'لا توجد سجلات ظاهرة للتصدير.' : 'No visible records to export.',
          'warning'
        );
        return;
      }

      const headers = isArabic()
        ? ['الاسم', 'اسم المستخدم', 'رقم الهاتف']
        : ['Name', 'Username', 'Phone'];
      const esc = (v) => `"${String(v ?? '').replace(/"/g, '""')}"`;

      const rows = visible.map((card) => {
        const name = card.querySelector('.record-name')?.textContent?.trim() || '';
        const infoVals = card.querySelectorAll('.record-info-value');
        const username = infoVals[0]?.textContent?.trim() || '';
        const phone = infoVals[1]?.textContent?.trim() || '';
        return [name, username, phone].map(esc).join(',');
      });

      const csv = '\uFEFF' + [headers.map(esc).join(','), ...rows].join('\r\n');
      const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
      const link = document.createElement('a');
      link.href = URL.createObjectURL(blob);
      link.download = `parents-${new Date().toISOString().slice(0, 10)}.csv`;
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
