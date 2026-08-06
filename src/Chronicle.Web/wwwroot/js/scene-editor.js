// Scene editor: EasyMDE content/synopsis editors, live word count, 30s auto-save, snapshots.
(function () {
    'use strict';

    var root = document.getElementById('sceneEditor');
    if (!root || !window.EasyMDE) {
        return;
    }

    var sceneId = root.getAttribute('data-scene-id');
    var AUTOSAVE_INTERVAL = 30000;

    var tokenMeta = document.querySelector('meta[name="csrf-token"]');
    var token = tokenMeta ? tokenMeta.getAttribute('content') : '';

    var contentEl = document.getElementById('contentEditor');
    var synopsisEl = document.getElementById('synopsisEditor');
    var titleEl = document.getElementById('Input_Title');
    var statusSelect = document.getElementById('Input_Status');
    var povEl = document.getElementById('Input_PointOfView');
    var targetEl = document.getElementById('Input_WordCountTarget');
    var timelineEl = document.getElementById('Input_TimelinePosition');

    var wordCountEl = document.getElementById('wordCount');
    var targetLabel = document.getElementById('targetLabel');
    var targetValue = document.getElementById('targetValue');
    var targetProgress = document.getElementById('targetProgress');
    var targetBar = document.getElementById('targetBar');
    var saveStatus = document.getElementById('saveStatus');
    var errorBox = document.getElementById('editorError');
    var saveBtn = document.getElementById('saveBtn');
    var snapshotBtn = document.getElementById('snapshotBtn');

    // Mirror WordCountHelper (server): count whitespace-delimited tokens.
    function countWords(text) {
        if (!text) {
            return 0;
        }
        var matches = text.match(/\S+/g);
        return matches ? matches.length : 0;
    }

    var contentMde = new EasyMDE({
        element: contentEl,
        spellChecker: false,
        status: false,
        autoDownloadFontAwesome: true,
        minHeight: '420px',
        placeholder: 'Start writing your scene\u2026'
    });

    var synopsisMde = new EasyMDE({
        element: synopsisEl,
        spellChecker: false,
        status: false,
        minHeight: '120px',
        toolbar: ['bold', 'italic', 'heading', '|', 'unordered-list', 'ordered-list', '|', 'preview']
    });

    var dirty = false;
    var saving = false;

    function markDirty() {
        dirty = true;
        setStatus('Unsaved changes\u2026');
    }

    function setStatus(text) {
        if (saveStatus) {
            saveStatus.textContent = text;
        }
    }

    function updateWordCount() {
        var count = countWords(contentMde.value());
        if (wordCountEl) {
            wordCountEl.textContent = count.toLocaleString();
        }
        var target = parseInt(targetEl && targetEl.value, 10) || 0;
        if (target > 0) {
            var percent = Math.min(100, Math.round(count * 100 / target));
            targetProgress.classList.remove('d-none');
            targetLabel.classList.remove('d-none');
            targetValue.textContent = target.toLocaleString();
            targetBar.style.width = percent + '%';
            targetBar.setAttribute('aria-valuenow', percent);
        } else {
            targetProgress.classList.add('d-none');
            targetLabel.classList.add('d-none');
        }
    }

    function collectBody() {
        var params = new URLSearchParams();
        params.append('Input.Title', titleEl ? titleEl.value : '');
        params.append('Input.Content', contentMde.value());
        params.append('Input.Synopsis', synopsisMde.value());
        params.append('Input.Status', statusSelect ? statusSelect.value : '');
        params.append('Input.PointOfView', povEl ? povEl.value : '');
        params.append('Input.WordCountTarget', targetEl ? targetEl.value : '');
        params.append('Input.TimelinePosition', timelineEl ? timelineEl.value : '');
        return params;
    }

    function showError(message) {
        if (!errorBox) {
            return;
        }
        errorBox.textContent = message;
        errorBox.classList.remove('d-none');
    }

    function clearError() {
        if (errorBox) {
            errorBox.classList.add('d-none');
        }
    }

    function save(handler, label) {
        if (saving) {
            return Promise.resolve(false);
        }
        if (!titleEl || !titleEl.value.trim()) {
            showError('Title is required before saving.');
            return Promise.resolve(false);
        }
        clearError();
        saving = true;
        setStatus('Saving\u2026');

        var url = window.location.pathname + '?handler=' + handler + '&id=' + sceneId;
        var body = collectBody();
        if (label) {
            body.append('label', label);
        }
        return fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8',
                'RequestVerificationToken': token
            },
            body: body.toString()
        }).then(function (response) {
            if (!response.ok) {
                return response.text().then(function (text) {
                    throw new Error(text || 'Save failed.');
                });
            }
            return response.json();
        }).then(function (data) {
            dirty = false;
            if (wordCountEl && typeof data.wordCount === 'number') {
                wordCountEl.textContent = data.wordCount.toLocaleString();
            }
            setStatus((data.snapshot ? 'Snapshot saved' : 'Saved') + ' at ' + data.savedAt);
            return true;
        }).catch(function (err) {
            showError(err.message || 'Save failed.');
            setStatus('Save failed');
            return false;
        }).finally(function () {
            saving = false;
        });
    }

    // ---- Wire up change tracking ----
    contentMde.codemirror.on('change', function () {
        updateWordCount();
        markDirty();
    });
    synopsisMde.codemirror.on('change', markDirty);

    [titleEl, statusSelect, povEl, timelineEl].forEach(function (el) {
        if (el) {
            el.addEventListener('input', markDirty);
            el.addEventListener('change', markDirty);
        }
    });
    if (targetEl) {
        targetEl.addEventListener('input', function () {
            updateWordCount();
            markDirty();
        });
    }

    if (saveBtn) {
        saveBtn.addEventListener('click', function () {
            save('AutoSave');
        });
    }
    if (snapshotBtn) {
        snapshotBtn.addEventListener('click', function () {
            var label = window.prompt('Optional label for this snapshot:', '');
            if (label === null) {
                return;
            }
            save('Snapshot', label.trim());
        });
    }

    // ---- Auto-save loop (non-blocking, only when dirty) ----
    window.setInterval(function () {
        if (dirty && !saving) {
            save('AutoSave');
        }
    }, AUTOSAVE_INTERVAL);

    // Warn before leaving with unsaved changes.
    window.addEventListener('beforeunload', function (e) {
        if (dirty) {
            e.preventDefault();
            e.returnValue = '';
        }
    });

    updateWordCount();
})();
