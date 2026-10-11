/**
 * Admin Portal - Sanad Management Page Scripts
 * Standalone Bulletproof Modal System & Real-Time Search
 */

// =========================================================================
// 1. Modal Controller
// =========================================================================

function openModal(modalId) {
    var modalEl = typeof modalId === 'string' ? document.getElementById(modalId) : modalId;
    if (!modalEl) return;

    // Escapes any CSS transform/overflow context on parent containers
    if (modalEl.parentElement !== document.body) {
        document.body.appendChild(modalEl);
    }

    // Close any other open modals first
    closeAllModals();

    modalEl.style.display = 'flex';
    void modalEl.offsetHeight; // force reflow
    modalEl.classList.add('show', 'is-open');
    modalEl.setAttribute('aria-hidden', 'false');
    document.body.style.overflow = 'hidden';

    // Remove any orphaned bootstrap backdrops
    document.querySelectorAll('.modal-backdrop').forEach(function (b) { b.remove(); });

    // Auto-focus first input field
    setTimeout(function () {
        var firstInput = modalEl.querySelector('input:not([type="hidden"]), select, textarea');
        if (firstInput) firstInput.focus();
    }, 100);
}

function closeModal(modalId) {
    var modalEl = typeof modalId === 'string' ? document.getElementById(modalId) : modalId;
    if (!modalEl) return;

    modalEl.classList.remove('show', 'is-open');
    modalEl.setAttribute('aria-hidden', 'true');
    modalEl.style.display = 'none';

    // Remove orphaned backdrops
    document.querySelectorAll('.modal-backdrop').forEach(function (b) { b.remove(); });

    // Restore body scroll if no modals remain open
    var remainingOpen = document.querySelectorAll('.modal.show, .modal.is-open');
    if (remainingOpen.length === 0) {
        document.body.style.overflow = '';
    }
}

function closeAllModals() {
    document.querySelectorAll('.modal').forEach(function (m) {
        m.classList.remove('show', 'is-open');
        m.setAttribute('aria-hidden', 'true');
        m.style.display = 'none';
    });
    document.body.style.overflow = '';
    document.querySelectorAll('.modal-backdrop').forEach(function (b) { b.remove(); });
}

// Global modal event listeners
document.addEventListener('DOMContentLoaded', function () {
    // Esc key closes modals
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' || e.key === 'Esc') {
            closeAllModals();
        }
    });

    // Clicking on backdrop (outside modal-dialog) closes the modal
    document.addEventListener('click', function (e) {
        if (e.target && e.target.classList && e.target.classList.contains('modal')) {
            closeModal(e.target);
        }
    });

    // Delegated close button handler
    document.addEventListener('click', function (e) {
        var dismissBtn = e.target.closest('[data-bs-dismiss="modal"]');
        if (dismissBtn) {
            var parentModal = dismissBtn.closest('.modal');
            if (parentModal) {
                closeModal(parentModal);
            }
        }
    });
});

// =========================================================================
// 2. Modal Open Triggers
// =========================================================================

function openAddExternalSanadModal() {
    var form = document.getElementById('externalSanadForm');
    if (form) form.reset();
    var grantedAt = document.getElementById('extGrantedAt');
    if (grantedAt && !grantedAt.value) {
        var today = new Date().toISOString().split('T')[0];
        grantedAt.value = today;
    }
    openModal('addExternalSanadModal');
}

function openRevokeModal(sanadId, studentName, riwaya) {
    var idInput = document.getElementById('revokeSanadId');
    if (idInput) idInput.value = sanadId;

    var textEl = document.getElementById('revokeTargetText');
    if (textEl) {
        textEl.innerText = `هل تؤكد إلغاء سند (${riwaya}) للطالب ${studentName}؟ سيتم أيضاً إلغاء صلاحية أي شهادة مرتبطة به تلقائياً.`;
    }

    var reasonInput = document.getElementById('revokeReason');
    if (reasonInput) reasonInput.value = '';

    openModal('revokeSanadModal');
}

// =========================================================================
// 3. API Actions & Form Submissions
// =========================================================================

function getAdminCsrfToken() {
    return document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
}

async function submitExternalSanad(e) {
    e.preventDefault();
    var payload = {
        studentId: document.getElementById('extStudentId').value,
        riwayaId: document.getElementById('extRiwayaId').value,
        trackType: parseInt(document.getElementById('extTrackType').value, 10),
        recitationMode: parseInt(document.getElementById('extRecitationMode').value, 10),
        ijazaKind: document.getElementById('extIjazaKind').value ? parseInt(document.getElementById('extIjazaKind').value, 10) : null,
        scope: 1, // FullQuran
        externalMujizName: document.getElementById('extMujizName').value,
        grantedAt: document.getElementById('extGrantedAt').value,
        grantedAtHijri: document.getElementById('extGrantedAtHijri').value || null,
        grantPlace: document.getElementById('extGrantPlace').value || null
    };

    try {
        var res = await fetch('/Admin/SanadManagement/AddExternalSanad', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': getAdminCsrfToken()
            },
            body: JSON.stringify(payload)
        });
        var data = await res.json();
        if (data.success) {
            closeModal('addExternalSanadModal');
            alert('تمت إضافة الإجازة الخارجية بنجاح');
            window.location.reload();
        } else {
            alert(data.message || 'حدث خطأ أثناء حفظ الإجازة');
        }
    } catch (err) {
        alert('تعذر الاتصال بالخادم، يرجى المحاولة لاحقاً');
    }
}

async function submitRevokeSanad(e) {
    e.preventDefault();
    var sanadId = document.getElementById('revokeSanadId').value;
    var reason = document.getElementById('revokeReason').value;

    try {
        var form = new FormData();
        form.append('reason', reason);

        var res = await fetch(`/Admin/SanadManagement/RevokeSanad?sanadId=${sanadId}`, {
            method: 'POST',
            headers: {
                'RequestVerificationToken': getAdminCsrfToken()
            },
            body: form
        });
        var data = await res.json();
        if (data.success) {
            closeModal('revokeSanadModal');
            alert('تم إلغاء السند بنجاح');
            window.location.reload();
        } else {
            alert(data.message || 'حدث خطأ');
        }
    } catch (err) {
        alert('تعذر الاتصال بالخادم');
    }
}

async function toggleVerifyChain(chainId, isVerified) {
    if (!confirm(isVerified ? 'هل تؤكد اعتماد هذا السند؟' : 'هل تريد إلغاء اعتماد هذا السند؟')) return;
    try {
        var res = await fetch(`/Admin/SanadManagement/VerifyChain?chainId=${chainId}&isVerified=${isVerified}`, {
            method: 'POST',
            headers: {
                'RequestVerificationToken': getAdminCsrfToken()
            }
        });
        var data = await res.json();
        if (data.success) {
            window.location.reload();
        } else {
            alert(data.message || 'حدث خطأ');
        }
    } catch (err) {
        alert('تعذر الاتصال بالخادم');
    }
}

async function issueSanadCert(sanadId) {
    if (!confirm('هل تريد إصدار شهادة معتمدة لهذا السند الآن؟')) return;
    try {
        var res = await fetch(`/Admin/SanadManagement/IssueCertificate?sanadId=${sanadId}`, {
            method: 'POST',
            headers: {
                'RequestVerificationToken': getAdminCsrfToken()
            }
        });
        var data = await res.json();
        if (data.success) {
            alert('تم إصدار الشهادة بنجاح!');
            window.location.reload();
        } else {
            alert(data.message || 'تعذر إصدار الشهادة');
        }
    } catch (err) {
        alert('تعذر الاتصال بالخادم');
    }
}

// =========================================================================
// 4. Client-Side Instant Table Filter
// =========================================================================

function filterTable(tableId, query) {
    var filter = (query || '').trim().toLowerCase();

    // 1. Filter Desktop Table Rows
    var table = document.getElementById(tableId);
    var visibleRows = 0;
    if (table) {
        var rows = table.querySelectorAll('tbody tr');
        rows.forEach(function (row) {
            var text = row.innerText.toLowerCase();
            if (text.indexOf(filter) > -1) {
                row.style.display = '';
                visibleRows++;
            } else {
                row.style.display = 'none';
            }
        });
    }

    // 2. Filter Mobile Cards
    var cardsId = tableId.replace('Table', 'Cards');
    var cardsContainer = document.getElementById(cardsId);
    var visibleCards = 0;
    if (cardsContainer) {
        var cards = cardsContainer.querySelectorAll('.sanad-mobile-card');
        cards.forEach(function (card) {
            var text = card.innerText.toLowerCase();
            if (text.indexOf(filter) > -1) {
                card.style.display = '';
                visibleCards++;
            } else {
                card.style.display = 'none';
            }
        });
    }

    var countEl = document.getElementById(tableId + 'Count');
    if (countEl) {
        var isMobile = window.innerWidth <= 768;
        countEl.innerText = (isMobile && cardsContainer) ? visibleCards : visibleRows;
    }
}
