/**
 * ============================================================================
 * Wird Drawer - Form Controls, Surah Range Filtering & Multi-Location Helpers
 * ============================================================================
 * Manages card activation toggles, quantity and unit radios, equivalent chips,
 * rating button states, From->To Surah option filtering, and dynamic extra
 * ranges under the same wird card (sharing one evaluation, note, and upcoming).
 * ============================================================================
 */

// Cached master list & O(1) lookup map of Surah options ({ value, text })
window.__hafizMasterSurahOptions = window.__hafizMasterSurahOptions || null;
window.__hafizMasterSurahMap = window.__hafizMasterSurahMap || null;

function getMasterSurahOptions(sourceSelect) {
    if (Array.isArray(window.__hafizMasterSurahOptions) && window.__hafizMasterSurahOptions.length > 0) {
        return window.__hafizMasterSurahOptions;
    }

    // 1. Prefer the single shared <template id="hafizSurahOptionsTemplate"> (zero duplicate DOM nodes)
    const tpl = document.getElementById('hafizSurahOptionsTemplate');
    if (tpl && tpl.content && tpl.content.children && tpl.content.children.length > 0) {
        window.__hafizMasterSurahOptions = Array.from(tpl.content.children).map(opt => ({
            value: opt.value ?? opt.getAttribute('value') ?? '',
            text: opt.textContent
        }));
        return window.__hafizMasterSurahOptions;
    }

    // 2. Fallback to any pre-populated select (e.g. Sanad drawer or test harness with > 2 options)
    const refSelect = (sourceSelect && sourceSelect.options && sourceSelect.options.length > 2)
        ? sourceSelect
        : document.querySelector('#drawerPanel select.surah-select');
    if (refSelect && refSelect.options && refSelect.options.length > 2) {
        window.__hafizMasterSurahOptions = Array.from(refSelect.options).map(opt => ({
            value: opt.value,
            text: opt.textContent
        }));
        return window.__hafizMasterSurahOptions;
    }

    // 3. Fallback from QURAN_SURAHS if available
    if (typeof QURAN_SURAHS !== 'undefined' && Array.isArray(QURAN_SURAHS)) {
        const isAr = (document.documentElement.dir || 'rtl').toLowerCase() === 'rtl';
        window.__hafizMasterSurahOptions = [
            { value: '', text: isAr ? 'اختر السورة' : 'Select Surah' },
            ...QURAN_SURAHS.map(s => ({ value: String(s.id), text: `${s.id}. ${s.name}` }))
        ];
        return window.__hafizMasterSurahOptions;
    }

    return [];
}

function getMasterSurahMap(sourceSelect) {
    if (window.__hafizMasterSurahMap instanceof Map && window.__hafizMasterSurahMap.size > 0) {
        return window.__hafizMasterSurahMap;
    }
    const opts = getMasterSurahOptions(sourceSelect);
    const map = new Map();
    opts.forEach(o => map.set(String(o.value), o.text));
    if (map.size > 0) {
        window.__hafizMasterSurahMap = map;
    }
    return map;
}

function getSurahOptionLabel(val, sourceSelect) {
    const key = (val !== null && val !== undefined) ? String(val) : '';
    const map = getMasterSurahMap(sourceSelect);
    if (map.has(key)) return map.get(key);
    const isAr = (document.documentElement.dir || 'rtl').toLowerCase() === 'rtl';
    return key ? key : (isAr ? 'اختر السورة' : 'Select Surah');
}

function isSurahSelectExpanded(selectEl) {
    if (!selectEl) return false;
    return selectEl.dataset?.expanded === '1' || (selectEl.options && selectEl.options.length > 2);
}

/**
 * Sets a Surah <select>'s displayed value in O(1) time without creating 115 <option> nodes.
 * If the select is still in single-option stub mode, updates its single option in place.
 */
function setSurahSelectValueFast(selectEl, value) {
    if (!selectEl) return;
    const strVal = (value !== null && value !== undefined) ? String(value) : '';

    if (isSurahSelectExpanded(selectEl)) {
        if (selectEl.value !== strVal) selectEl.value = strVal;
        return;
    }

    const label = getSurahOptionLabel(strVal, selectEl);
    if (selectEl.options && selectEl.options.length === 1) {
        const opt = selectEl.options[0];
        if (opt.value !== strVal) opt.value = strVal;
        if (opt.textContent !== label) opt.textContent = label;
    } else {
        selectEl.textContent = '';
        const opt = document.createElement('option');
        opt.value = strVal;
        opt.textContent = label;
        selectEl.appendChild(opt);
    }
    selectEl.value = strVal;
}
window.setSurahSelectValueFast = setSurahSelectValueFast;

/**
 * Expands a single `fromSurah` select from the shared <template> on first user interaction.
 */
function ensureSurahSelectPopulated(selectEl) {
    if (!selectEl || isSurahSelectExpanded(selectEl)) return;

    const currentVal = selectEl.value ?? '';
    const tpl = document.getElementById('hafizSurahOptionsTemplate');
    if (tpl && tpl.content && tpl.content.children && tpl.content.children.length > 0) {
        selectEl.textContent = '';
        selectEl.appendChild(tpl.content.cloneNode(true));
    } else {
        const masterOptions = getMasterSurahOptions();
        if (!masterOptions.length) return;
        const frag = document.createDocumentFragment();
        masterOptions.forEach(opt => {
            const optionEl = document.createElement('option');
            optionEl.value = opt.value;
            optionEl.textContent = opt.text;
            frag.appendChild(optionEl);
        });
        selectEl.textContent = '';
        selectEl.appendChild(frag);
    }

    if (selectEl.dataset) selectEl.dataset.expanded = '1';
    selectEl.value = currentVal;
}
window.ensureSurahSelectPopulated = ensureSurahSelectPopulated;

/**
 * Finds the paired `fromSurah` select for any `toSurah` select (main card or extra range card).
 */
function findPairedFromSurahSelect(toSelect) {
    if (!toSelect) return null;
    if (toSelect.id && toSelect.id.startsWith('toSurah-')) {
        return document.getElementById('fromSurah-' + toSelect.id.slice('toSurah-'.length));
    }
    if (toSelect.classList?.contains('extra-to-surah')) {
        return toSelect.closest('.extra-wird-range-card')?.querySelector('.extra-from-surah') || null;
    }
    return null;
}

/**
 * On-demand expansion triggered when the user clicks, touches, focuses, or keys into
 * a specific Surah <select>. Expands ONLY that one select (~1-2ms) right before opening.
 */
function expandSurahSelectOnDemand(selectEl) {
    if (!selectEl || !selectEl.classList?.contains('surah-select')) return;

    const isToSelect =
        (selectEl.id && selectEl.id.startsWith('toSurah-')) ||
        selectEl.classList.contains('extra-to-surah');

    if (isToSelect) {
        const fromSelect = findPairedFromSurahSelect(selectEl);
        if (fromSelect) {
            filterToSurahOptions(fromSelect, selectEl, selectEl.value, true);
            return;
        }
    }

    ensureSurahSelectPopulated(selectEl);
}
window.expandSurahSelectOnDemand = expandSurahSelectOnDemand;

/**
 * Filters `toSelect` options so that when a `fromSurah` is selected,
 * `toSelect` ONLY lists surahs starting from `fromSurah` up to Surah 114.
 * If the currently selected `toSurah` is before `fromSurah`, it automatically
 * moves to `fromSurah`.
 *
 * When `toSelect` is still in single-option stub mode and `forceExpand` is false,
 * updates only its single stub option in O(1) (~0.05ms) so opening the drawer
 * never inserts hundreds of <option> DOM nodes during the transition.
 *
 * @param {HTMLSelectElement} fromSelect
 * @param {HTMLSelectElement} toSelect
 * @param {string|number|null} [preferredToValue]
 * @param {boolean} [forceExpand=false]
 * @returns {string} The resulting value of `toSelect`
 */
function filterToSurahOptions(fromSelect, toSelect, preferredToValue, forceExpand = false) {
    if (!fromSelect || !toSelect) return '';

    const masterOptions = getMasterSurahOptions(fromSelect);
    if (!masterOptions.length) return toSelect.value || '';

    const fromNum = parseInt(fromSelect.value, 10);
    const hasFrom = !isNaN(fromNum) && fromNum > 0;
    const filterKey = hasFrom ? String(fromNum) : 'all';

    const currentToRaw = (preferredToValue !== undefined && preferredToValue !== null)
        ? String(preferredToValue)
        : toSelect.value;
    const currentToNum = parseInt(currentToRaw, 10);

    // Determine target selected value (auto-clamp ToSurah >= FromSurah)
    let nextValue = '';
    if (hasFrom) {
        if (!isNaN(currentToNum) && currentToNum >= fromNum) {
            nextValue = String(currentToNum);
        } else {
            nextValue = String(fromNum);
        }
    } else {
        nextValue = (!isNaN(currentToNum) && currentToNum > 0) ? String(currentToNum) : '';
    }

    // Ultra-fast stub path: if user hasn't opened this ToSurah dropdown yet, update 1 stub option
    if (!forceExpand && !isSurahSelectExpanded(toSelect)) {
        setSurahSelectValueFast(toSelect, nextValue);
        if (toSelect.dataset) toSelect.dataset.filteredFrom = '';
        return toSelect.value;
    }

    // Fast path for expanded select: if options already match this exact `fromNum`, skip rebuild
    const alreadyFiltered =
        isSurahSelectExpanded(toSelect) &&
        toSelect.dataset &&
        toSelect.dataset.filteredFrom === filterKey;

    if (!alreadyFiltered) {
        // Filter options: when fromSurah is selected, show ONLY surahs >= fromNum (starting from fromNum to 114)
        const allowedOptions = hasFrom
            ? masterOptions.filter(opt => {
                const n = parseInt(opt.value, 10);
                return !isNaN(n) && n >= fromNum;
            })
            : masterOptions;

        const needsRebuild =
            !toSelect.options ||
            toSelect.options.length !== allowedOptions.length ||
            (allowedOptions.length > 0 && toSelect.options[0]?.value !== allowedOptions[0].value);

        if (needsRebuild) {
            const frag = document.createDocumentFragment();
            allowedOptions.forEach(opt => {
                const optionEl = document.createElement('option');
                optionEl.value = opt.value;
                optionEl.textContent = opt.text;
                frag.appendChild(optionEl);
            });
            toSelect.textContent = '';
            toSelect.appendChild(frag);
        }

        if (toSelect.dataset) {
            toSelect.dataset.expanded = '1';
            toSelect.dataset.filteredFrom = filterKey;
        }
    }

    if (toSelect.value !== nextValue) {
        toSelect.value = nextValue;
    }

    return toSelect.value;
}
window.filterToSurahOptions = filterToSurahOptions;

function initLazySurahSelectDelegation() {
    const list = document.getElementById('drawerWirdsList');
    if (!list || list.dataset.lazySurahBound === '1') return;
    list.dataset.lazySurahBound = '1';

    const handleTrigger = (e) => {
        const target = e.target;
        if (target && target.tagName === 'SELECT' && target.classList.contains('surah-select')) {
            expandSurahSelectOnDemand(target);
        }
    };

    list.addEventListener('pointerdown', handleTrigger, { passive: true });
    list.addEventListener('mousedown', handleTrigger, { passive: true });
    list.addEventListener('focusin', handleTrigger);
    list.addEventListener('keydown', handleTrigger);
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initLazySurahSelectDelegation);
} else {
    initLazySurahSelectDelegation();
}

function onFromSurahChanged(typeKey, val) {
    const fromSelect = document.getElementById(`fromSurah-${typeKey}`);
    const toSelect = document.getElementById(`toSurah-${typeKey}`);
    const nextToVal = filterToSurahOptions(fromSelect, toSelect);

    const student = window.classStudents?.[window.selectedStudentIndex];
    if (student && student.wirds?.[typeKey]) {
        const fromNum = parseInt(val, 10);
        const toNum = parseInt(nextToVal, 10);
        student.wirds[typeKey].fromSurah = (!isNaN(fromNum) && fromNum > 0) ? fromNum : null;
        student.wirds[typeKey].toSurah = (!isNaN(toNum) && toNum > 0) ? toNum : null;
    }
}

function onToSurahChanged(typeKey, val) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    if (student && student.wirds?.[typeKey]) {
        const toNum = parseInt(val, 10);
        student.wirds[typeKey].toSurah = (!isNaN(toNum) && toNum > 0) ? toNum : null;
    }
}

function toggleWirdCard(typeKey, isActive) {
    const student = window.classStudents[window.selectedStudentIndex];
    if (student && student.wirds[typeKey]) {
        student.wirds[typeKey].active = isActive;
        const box = document.getElementById(`wbox-${typeKey}`);
        const statusLabel = document.getElementById(`wstatus-${typeKey}`);
        if (box) box.classList.toggle('is-disabled', !isActive);
        if (statusLabel) {
            statusLabel.textContent = isActive ? 'مفعل' : 'معطل';
            statusLabel.style.color = isActive ? '#16a34a' : 'var(--text-medium)';
        }
    }
}

function onAmountChanged(typeKey, val) {
    const student = window.classStudents[window.selectedStudentIndex];
    if (student && student.wirds[typeKey]) {
        const rawNum = parseFloat(val);
        student.wirds[typeKey].amount = !isNaN(rawNum) && rawNum > 0 ? rawNum : null;
        if (!student.wirds[typeKey].active && !isNaN(rawNum) && rawNum > 0) {
            toggleWirdCard(typeKey, true);
            const toggle = document.getElementById(`wtoggle-${typeKey}`);
            if (toggle) toggle.checked = true;
        }
    }
}

function onUnitChanged(typeKey, unitVal) {
    const student = window.classStudents[window.selectedStudentIndex];
    if (student && student.wirds[typeKey]) {
        const unit = parseInt(unitVal, 10);
        student.wirds[typeKey].amountUnit = unit;
        updateUnitRadioUI(typeKey, unit);

        const equivGroup = document.getElementById(`equivGroup-${typeKey}`);
        if (equivGroup) {
            equivGroup.style.display = unit === 1 ? 'block' : 'none';
        }
    }
}

function updateUnitRadioUI(typeKey, unitVal) {
    const unitGroup = document.getElementById(`unitGroup-${typeKey}`);
    if (!unitGroup) return;

    const unit = parseInt(unitVal, 10);
    const targetRadio = unitGroup.querySelector(`input[type="radio"][value="${unit}"]`);
    if (!targetRadio) return;

    const targetOpt = targetRadio.closest('.unit-radio-option');
    const prevOpt = unitGroup.querySelector('.unit-radio-option.is-selected');

    if (prevOpt !== targetOpt) {
        if (prevOpt) prevOpt.classList.remove('is-selected');
        if (targetOpt) targetOpt.classList.add('is-selected');
    }
    if (!targetRadio.checked) {
        targetRadio.checked = true;
    }
}

function setEquivalentPageChip(typeKey, val) {
    const student = window.classStudents[window.selectedStudentIndex];
    if (student && student.wirds[typeKey]) {
        student.wirds[typeKey].equivalentPages = val;
        const equivGroup = document.getElementById(`equivGroup-${typeKey}`);
        if (equivGroup) {
            equivGroup.querySelectorAll('.chip').forEach(c => {
                c.classList.toggle('is-active', parseFloat(c.dataset.val) === val);
            });
        }
    }
}

/* ============================================================================
 * Additional Locations / Extra Ranges Under the Same Wird Card
 * ============================================================================ */

function getIsArabicUi() {
    return (document.documentElement.dir || 'rtl').toLowerCase() === 'rtl';
}

function escapeAttrValue(val) {
    if (val === null || val === undefined) return '';
    return String(val)
        .replace(/&/g, '&amp;')
        .replace(/"/g, '&quot;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;');
}

function syncExtraRangesFromDom(typeKey) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    const wird = student?.wirds?.[typeKey];
    if (!wird || !Array.isArray(wird.extraRanges)) return;

    const container = document.getElementById(`extraRanges-${typeKey}`);
    if (!container) return;

    wird.extraRanges.forEach((range, idx) => {
        const card = container.querySelector(`.extra-wird-range-card[data-extra-index="${idx}"]`);
        if (!card) return;

        const amountEl = card.querySelector('.extra-amount-input');
        if (amountEl) {
            const raw = amountEl.value.trim();
            range.amount = raw !== '' && !isNaN(raw) && Number(raw) > 0 ? parseFloat(raw) : '';
        }

        const checkedRadio = card.querySelector('.extra-unit-radio:checked');
        if (checkedRadio) {
            range.amountUnit = parseInt(checkedRadio.value, 10);
        }

        const fromSurahEl = card.querySelector('.extra-from-surah');
        if (fromSurahEl) {
            const v = parseInt(fromSurahEl.value, 10);
            range.fromSurah = (!isNaN(v) && v > 0) ? v : '';
        }

        const fromAyahEl = card.querySelector('.extra-from-ayah');
        if (fromAyahEl) {
            range.fromAyah = fromAyahEl.value.trim();
        }

        const toSurahEl = card.querySelector('.extra-to-surah');
        if (toSurahEl) {
            const v = parseInt(toSurahEl.value, 10);
            range.toSurah = (!isNaN(v) && v > 0) ? v : '';
        }

        const toAyahEl = card.querySelector('.extra-to-ayah');
        if (toAyahEl) {
            const rawTo = toAyahEl.value.trim();
            range.toAyah = rawTo !== '' && !isNaN(rawTo) ? parseInt(rawTo, 10) : '';
        }
    });
}
window.syncExtraRangesFromDom = syncExtraRangesFromDom;

function addExtraWirdRange(typeKey) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    const cfg = window.WIRD_TYPE_CONFIG?.[typeKey];
    if (!student || !student.wirds?.[typeKey] || !cfg) return;

    const wird = student.wirds[typeKey];
    if (!Array.isArray(wird.extraRanges)) {
        wird.extraRanges = [];
    }

    // Preserve any edits currently in DOM before adding
    syncExtraRangesFromDom(typeKey);

    // Ensure parent card is active
    if (!wird.active) {
        toggleWirdCard(typeKey, true);
        const toggle = document.getElementById(`wtoggle-${typeKey}`);
        if (toggle) toggle.checked = true;
    }

    const newRange = typeof createExtraWirdRange === 'function'
        ? createExtraWirdRange(wird.amountUnit ?? cfg.defaultUnit ?? 0)
        : {
            uid: 'xr_' + Date.now(),
            amount: '',
            amountUnit: wird.amountUnit ?? cfg.defaultUnit ?? 0,
            equivalentPages: 0.5,
            fromSurah: '',
            fromAyah: '',
            toSurah: '',
            toAyah: ''
        };

    wird.extraRanges.push(newRange);
    renderExtraWirdRanges(typeKey, wird);

    // Smoothly focus newly added amount field
    const container = document.getElementById(`extraRanges-${typeKey}`);
    const newIndex = wird.extraRanges.length - 1;
    const newCard = container?.querySelector(`.extra-wird-range-card[data-extra-index="${newIndex}"]`);
    if (newCard) {
        newCard.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
        const amountInput = newCard.querySelector('.extra-amount-input');
        if (amountInput) amountInput.focus({ preventScroll: true });
    }
}
window.addExtraWirdRange = addExtraWirdRange;

function removeExtraWirdRange(typeKey, idx) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    const wird = student?.wirds?.[typeKey];
    if (!wird || !Array.isArray(wird.extraRanges)) return;

    syncExtraRangesFromDom(typeKey);
    if (idx < 0 || idx >= wird.extraRanges.length) return;

    wird.extraRanges.splice(idx, 1);
    renderExtraWirdRanges(typeKey, wird);
}
window.removeExtraWirdRange = removeExtraWirdRange;

function onExtraAmountChanged(typeKey, idx, val) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    const range = student?.wirds?.[typeKey]?.extraRanges?.[idx];
    if (!range) return;
    const rawNum = parseFloat(val);
    range.amount = !isNaN(rawNum) && rawNum > 0 ? rawNum : '';
}
window.onExtraAmountChanged = onExtraAmountChanged;

function onExtraUnitChanged(typeKey, idx, unitVal, radioEl) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    const range = student?.wirds?.[typeKey]?.extraRanges?.[idx];
    if (!range) return;

    const unit = parseInt(unitVal, 10);
    range.amountUnit = unit;

    const card = radioEl?.closest('.extra-wird-range-card');
    if (card) {
        card.querySelectorAll('.unit-radio-option').forEach(opt => {
            const inp = opt.querySelector('input[type="radio"]');
            opt.classList.toggle('is-selected', inp && parseInt(inp.value, 10) === unit);
        });
        const equivBox = card.querySelector('.extra-equiv-box');
        if (equivBox) {
            equivBox.style.display = unit === 1 ? 'block' : 'none';
        }
    }
}
window.onExtraUnitChanged = onExtraUnitChanged;

function setExtraEquivalentPageChip(typeKey, idx, val, btnEl) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    const range = student?.wirds?.[typeKey]?.extraRanges?.[idx];
    if (!range) return;

    range.equivalentPages = val;
    const box = btnEl?.closest('.extra-equiv-box');
    if (box) {
        box.querySelectorAll('.chip').forEach(c => {
            c.classList.toggle('is-active', parseFloat(c.dataset.val) === val);
        });
    }
}
window.setExtraEquivalentPageChip = setExtraEquivalentPageChip;

function onExtraFromSurahChanged(typeKey, idx, selectEl) {
    const card = selectEl?.closest('.extra-wird-range-card');
    const toSelect = card?.querySelector('.extra-to-surah');
    const nextToVal = filterToSurahOptions(selectEl, toSelect);

    const student = window.classStudents?.[window.selectedStudentIndex];
    const range = student?.wirds?.[typeKey]?.extraRanges?.[idx];
    if (range) {
        const fromNum = parseInt(selectEl.value, 10);
        const toNum = parseInt(nextToVal, 10);
        range.fromSurah = (!isNaN(fromNum) && fromNum > 0) ? fromNum : '';
        range.toSurah = (!isNaN(toNum) && toNum > 0) ? toNum : '';
    }
}
window.onExtraFromSurahChanged = onExtraFromSurahChanged;

function onExtraToSurahChanged(typeKey, idx, val) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    const range = student?.wirds?.[typeKey]?.extraRanges?.[idx];
    if (range) {
        const toNum = parseInt(val, 10);
        range.toSurah = (!isNaN(toNum) && toNum > 0) ? toNum : '';
    }
}
window.onExtraToSurahChanged = onExtraToSurahChanged;

function onExtraAyahChanged(typeKey, idx, field, val) {
    const student = window.classStudents?.[window.selectedStudentIndex];
    const range = student?.wirds?.[typeKey]?.extraRanges?.[idx];
    if (!range) return;
    if (field === 'fromAyah') {
        range.fromAyah = val.trim();
    } else if (field === 'toAyah') {
        const n = parseInt(val.trim(), 10);
        range.toAyah = !isNaN(n) ? n : '';
    }
}
window.onExtraAyahChanged = onExtraAyahChanged;

function renderExtraWirdRanges(typeKey, wird) {
    const container = document.getElementById(`extraRanges-${typeKey}`);
    const pill = document.getElementById(`ratingRangesPill-${typeKey}`);
    if (!container) return;

    const extras = Array.isArray(wird?.extraRanges) ? wird.extraRanges : [];
    const cfg = window.WIRD_TYPE_CONFIG?.[typeKey];
    const isAr = getIsArabicUi();

    // Update shared evaluation count pill
    if (pill) {
        if (extras.length > 0) {
            const totalRanges = extras.length + 1;
            pill.textContent = isAr
                ? `مشترك لـ ${totalRanges} مواضع`
                : `Applies to ${totalRanges} ranges`;
            pill.style.display = 'inline-flex';
        } else {
            pill.style.display = 'none';
        }
    }

    if (extras.length === 0) {
        container.innerHTML = '';
        return;
    }

    const units = cfg?.units || [
        { value: 0, labelAr: 'صفحات', labelEn: 'Pages' },
        { value: 2, labelAr: 'أجزاء', labelEn: 'Juz' }
    ];
    const supportsAyahEquiv = units.some(u => u.value === 1);

    const equivChoices = [
        { val: 0.2, label: '0.2' },
        { val: 0.25, label: '¼' },
        { val: 0.5, label: '½' },
        { val: 0.75, label: '¾' },
        { val: 1, label: '1' },
        { val: 1.5, label: '1.5' },
        { val: 2, label: '2' }
    ];

    container.innerHTML = extras.map((range, idx) => {
        const displayNum = idx + 2;
        const unitName = `unit-${typeKey}-extra-${idx}`;
        const activeUnit = range.amountUnit !== undefined && range.amountUnit !== null
            ? parseInt(range.amountUnit, 10)
            : (cfg?.defaultUnit ?? 0);
        const equivVal = range.equivalentPages ?? 0.5;
        const fromVal = range.fromSurah ? String(range.fromSurah) : '';
        const toVal = range.toSurah ? String(range.toSurah) : '';
        const fromLabel = escapeAttrValue(getSurahOptionLabel(fromVal));
        const toLabel = escapeAttrValue(getSurahOptionLabel(toVal));

        const unitsHtml = units.map(u => {
            const isSel = activeUnit === u.value;
            return `
                <label class="unit-radio-option ${isSel ? 'is-selected' : ''}">
                    <input type="radio" class="extra-unit-radio" name="${unitName}" value="${u.value}" ${isSel ? 'checked' : ''}
                           onchange="onExtraUnitChanged('${typeKey}', ${idx}, ${u.value}, this)">
                    <span class="unit-radio-circle"></span>
                    <span>${isAr ? u.labelAr : u.labelEn}</span>
                </label>
            `;
        }).join('');

        const equivHtml = supportsAyahEquiv ? `
            <div class="equivalent-pages-box extra-equiv-box" style="display: ${activeUnit === 1 ? 'block' : 'none'};">
                <label class="compact-label">${isAr ? 'ما يعادله بالصفحات تقريباً:' : 'Approximate equivalent pages:'}</label>
                <div class="equivalent-pages-chips">
                    ${equivChoices.map(c => `
                        <button type="button" class="chip ${parseFloat(equivVal) === c.val ? 'is-active' : ''}" data-val="${c.val}"
                                onclick="setExtraEquivalentPageChip('${typeKey}', ${idx}, ${c.val}, this)">${c.label}</button>
                    `).join('')}
                </div>
            </div>
        ` : '';

        return `
            <div class="extra-wird-range-card" data-extra-index="${idx}" data-uid="${range.uid || ''}">
                <div class="extra-range-header">
                    <div class="extra-range-title">
                        <span class="extra-range-num">${isAr ? `موضع إضافي ${displayNum}` : `Additional Range #${displayNum}`}</span>
                        <span class="extra-range-badge">${isAr ? 'نفس التقييم' : 'Same evaluation'}</span>
                    </div>
                    <button type="button" class="btn-remove-extra-range"
                            onclick="removeExtraWirdRange('${typeKey}', ${idx})"
                            title="${isAr ? 'حذف هذا الموضع' : 'Remove this range'}"
                            aria-label="${isAr ? 'حذف هذا الموضع' : 'Remove this range'}">
                        <i class='bx bx-trash'></i>
                    </button>
                </div>

                <div class="drawer-fields-grid">
                    <div class="field-item">
                        <label class="compact-label">${isAr ? 'المقدار المحدد:' : 'Amount:'}</label>
                        <input type="number" step="any" min="0.1" class="form-control form-control-prominent extra-amount-input"
                               value="${range.amount !== '' && range.amount !== null && range.amount !== undefined ? range.amount : ''}"
                               placeholder="${isAr ? 'المقدار' : 'Amount'}"
                               oninput="onExtraAmountChanged('${typeKey}', ${idx}, this.value)">
                    </div>
                    <div class="field-item">
                        <label class="compact-label">${isAr ? 'الوحدة:' : 'Unit:'}</label>
                        <div class="unit-radio-group" role="radiogroup">
                            ${unitsHtml}
                        </div>
                    </div>
                </div>

                ${equivHtml}

                <div class="drawer-range-grid" style="margin-bottom: 0;">
                    <div class="range-box">
                        <label class="compact-label">${isAr ? 'من سورة وآية:' : 'From Surah & Ayah:'}</label>
                        <div style="display: flex; gap: 6px;">
                            <select class="form-control surah-select extra-from-surah"
                                    onchange="onExtraFromSurahChanged('${typeKey}', ${idx}, this)">
                                <option value="${escapeAttrValue(fromVal)}">${fromLabel}</option>
                            </select>
                            <input type="text" class="form-control ayah-input extra-from-ayah"
                                   placeholder="${isAr ? 'الآية' : 'Ayah'}"
                                   value="${escapeAttrValue(range.fromAyah)}"
                                   oninput="onExtraAyahChanged('${typeKey}', ${idx}, 'fromAyah', this.value)">
                        </div>
                    </div>
                    <div class="range-box">
                        <label class="compact-label">${isAr ? 'إلى سورة وآية:' : 'To Surah & Ayah:'}</label>
                        <div style="display: flex; gap: 6px;">
                            <select class="form-control surah-select extra-to-surah"
                                    onchange="onExtraToSurahChanged('${typeKey}', ${idx}, this.value)">
                                <option value="${escapeAttrValue(toVal)}">${toLabel}</option>
                            </select>
                            <input type="number" class="form-control ayah-input extra-to-ayah"
                                   placeholder="${isAr ? 'الآية' : 'Ayah'}"
                                   value="${range.toAyah !== '' && range.toAyah !== null && range.toAyah !== undefined ? range.toAyah : ''}"
                                   oninput="onExtraAyahChanged('${typeKey}', ${idx}, 'toAyah', this.value)">
                        </div>
                    </div>
                </div>
            </div>
        `;
    }).join('');

    // Apply clamped From->To state cleanly in O(1) stub mode
    extras.forEach((range, idx) => {
        const card = container.querySelector(`.extra-wird-range-card[data-extra-index="${idx}"]`);
        if (!card) return;
        const fromSel = card.querySelector('.extra-from-surah');
        const toSel = card.querySelector('.extra-to-surah');
        if (fromSel && toSel) {
            const resultingTo = filterToSurahOptions(fromSel, toSel, range.toSurah ? String(range.toSurah) : '');
            const toNum = parseInt(resultingTo, 10);
            range.toSurah = (!isNaN(toNum) && toNum > 0) ? toNum : '';
        }
    });
}
window.renderExtraWirdRanges = renderExtraWirdRanges;

/* ============================================================================
 * Rating & Upcoming Controls
 * ============================================================================ */

function setRatingGrade(typeKey, gradeKey, statusNumber) {
    const student = window.classStudents[window.selectedStudentIndex];
    if (!student || !student.wirds[typeKey]) return;

    // If card was in upcoming mode, selecting a grade means it is now evaluated and no longer upcoming
    if (student.wirds[typeKey].isUpcoming) {
        student.wirds[typeKey].isUpcoming = false;
        const upcomingToggle = document.getElementById(`isUpcoming-${typeKey}`);
        if (upcomingToggle) upcomingToggle.checked = false;
        syncUpcomingRatingState(typeKey, false);
    }

    const currentGrade = student.wirds[typeKey].rating;
    const newGrade = (currentGrade === gradeKey) ? null : gradeKey;
    const newStatus = newGrade ? statusNumber : 0;

    student.wirds[typeKey].rating = newGrade;
    student.wirds[typeKey].status = newStatus;

    if (newGrade && !student.wirds[typeKey].active) {
        toggleWirdCard(typeKey, true);
        const toggle = document.getElementById(`wtoggle-${typeKey}`);
        if (toggle) toggle.checked = true;
    }

    updateRatingUI(typeKey, newGrade);

    if (newGrade && typeof showDrawerToast === 'function') {
        const meta = window.RATING_GRADES[newGrade];
        showDrawerToast(`تم تقييم ${window.WIRD_TYPE_CONFIG[typeKey].title} بـ (${meta.label})`, 'info');
    }
}

function clearWirdRating(typeKey) {
    const student = window.classStudents[window.selectedStudentIndex];
    if (student && student.wirds[typeKey]) {
        student.wirds[typeKey].rating = null;
        student.wirds[typeKey].status = 0;
        updateRatingUI(typeKey, null);
    }
}

function toggleUpcomingWird(typeKey, isUpcoming) {
    const student = window.classStudents[window.selectedStudentIndex];
    if (!student || !student.wirds[typeKey]) return;

    student.wirds[typeKey].isUpcoming = isUpcoming;

    if (isUpcoming) {
        // Upcoming wird cannot have a completion grade - reset rating
        student.wirds[typeKey].rating = null;
        student.wirds[typeKey].status = 0;
        updateRatingUI(typeKey, null);

        // Ensure card is active so it gets saved
        if (!student.wirds[typeKey].active) {
            toggleWirdCard(typeKey, true);
            const toggle = document.getElementById(`wtoggle-${typeKey}`);
            if (toggle) toggle.checked = true;
        }

        if (typeof showDrawerToast === 'function') {
            showDrawerToast(`تم تفعيل (${window.WIRD_TYPE_CONFIG[typeKey].title}) كوِرد قادم للجلسة القادمة`, 'info');
        }
    }

    syncUpcomingRatingState(typeKey, isUpcoming);
}

function syncUpcomingRatingState(typeKey, isUpcoming) {
    const group = document.getElementById(`ratingGroup-${typeKey}`);
    const badge = document.getElementById(`ratingBadge-${typeKey}`);
    const cardBox = document.getElementById(`wbox-${typeKey}`);

    if (cardBox) {
        cardBox.classList.toggle('is-upcoming-box', isUpcoming);
    }

    if (group) {
        group.classList.toggle('is-upcoming-mode', isUpcoming);
        if (isUpcoming) {
            const selectedBtn = group.querySelector('.rating-pill-btn.is-selected');
            if (selectedBtn) selectedBtn.classList.remove('is-selected');
        }
    }

    if (badge && isUpcoming) {
        const targetClass = 'wird-rating-badge rate-upcoming';
        if (badge.className !== targetClass) badge.className = targetClass;

        let iconEl = badge.querySelector('i');
        let textSpan = badge.querySelector('.badge-label-text');
        if (!textSpan) {
            badge.innerHTML = `<i class='bx bx-calendar-star'></i> <span class="badge-label-text">ورد قادم (مجدول ولم يُسمّع بعد)</span>`;
        } else {
            if (iconEl && iconEl.className !== 'bx bx-calendar-star') iconEl.className = 'bx bx-calendar-star';
            if (iconEl && iconEl.style.display !== 'inline-block') iconEl.style.display = 'inline-block';
            if (textSpan.textContent !== 'ورد قادم (مجدول ولم يُسمّع بعد)') textSpan.textContent = 'ورد قادم (مجدول ولم يُسمّع بعد)';
        }
    }

    const clearBtnUpcoming = document.getElementById(`ratingClear-${typeKey}`);
    if (clearBtnUpcoming && isUpcoming) {
        if (clearBtnUpcoming.style.display !== 'none') clearBtnUpcoming.style.display = 'none';
        clearBtnUpcoming.classList.add('is-hidden');
    }
}

function updateRatingUI(typeKey, ratingKey) {
    const group = document.getElementById(`ratingGroup-${typeKey}`);
    const badge = document.getElementById(`ratingBadge-${typeKey}`);
    const clearBtn = document.getElementById(`ratingClear-${typeKey}`);
    if (!group) return;

    const meta = ratingKey ? window.RATING_GRADES[ratingKey] : null;

    if (badge) {
        const targetClass = `wird-rating-badge ${meta ? 'rate-' + meta.classSuffix : 'rate-none'}`;
        if (badge.className !== targetClass) {
            badge.className = targetClass;
        }

        let iconEl = badge.querySelector('i');
        let textSpan = badge.querySelector('.badge-label-text');

        // Setup structure once if missing
        if (!textSpan) {
            badge.innerHTML = `<i class='bx'></i> <span class="badge-label-text"></span>`;
            iconEl = badge.querySelector('i');
            textSpan = badge.querySelector('.badge-label-text');
        }

        if (meta) {
            const iconClass = `bx ${meta.icon}`;
            if (iconEl && iconEl.className !== iconClass) iconEl.className = iconClass;
            if (iconEl && iconEl.style.display !== 'inline-block') iconEl.style.display = 'inline-block';
            if (textSpan.textContent !== meta.label) textSpan.textContent = meta.label;
        } else {
            if (iconEl && iconEl.style.display !== 'none') iconEl.style.display = 'none';
            if (textSpan.textContent !== 'لم يُسمّع / لم يُقيّم بعد') {
                textSpan.textContent = 'لم يُسمّع / لم يُقيّم بعد';
            }
        }
    }

    if (clearBtn) {
        const isVisible = !!meta;
        const targetDisplay = isVisible ? 'inline-flex' : 'none';
        if (clearBtn.style.display !== targetDisplay) clearBtn.style.display = targetDisplay;
        clearBtn.classList.toggle('is-hidden', !isVisible);
    }

    const prevSelected = group.querySelector('.rating-pill-btn.is-selected');
    const targetBtn = meta ? group.querySelector(`.rating-pill-btn[data-grade="${meta.grade}"]`) : null;

    if (prevSelected !== targetBtn) {
        if (prevSelected) prevSelected.classList.remove('is-selected');
        if (targetBtn) targetBtn.classList.add('is-selected');
    }
}
