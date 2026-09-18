(function (global) {
  'use strict';
  if (global.RazorRichText) return;

  function registerBlots() {
    if (typeof Quill === 'undefined' || Quill.__rteReady) return;
    var BlockEmbed = Quill.import('blots/block/embed');
    function DividerBlot() { BlockEmbed.apply(this, arguments); }
    DividerBlot.prototype = Object.create(BlockEmbed.prototype);
    DividerBlot.prototype.constructor = DividerBlot;
    DividerBlot.blotName = 'divider';
    DividerBlot.tagName = 'hr';
    DividerBlot.className = 'rte-ql-hr';
    Quill.register(DividerBlot);

    var SizeStyle = Quill.import('attributors/style/size');
    SizeStyle.whitelist = ['12px', '14px', '16px', '18px', '24px', '32px'];
    Quill.register(SizeStyle, true);

    var FontStyle = Quill.import('attributors/style/font');
    FontStyle.whitelist = ['sans-serif', 'serif', 'monospace'];
    Quill.register(FontStyle, true);
    Quill.__rteReady = true;
  }

  function htmlToPlain(html) {
    var d = document.createElement('div');
    d.innerHTML = html || '';
    return (d.textContent || '').replace(/\u00a0/g, ' ');
  }

  function htmlToMarkdown(html) {
    var d = document.createElement('div');
    d.innerHTML = html || '';
    function walk(node) {
      if (node.nodeType === 3) return node.nodeValue;
      if (node.nodeType !== 1) return '';
      var t = node.tagName.toLowerCase();
      var inner = Array.prototype.map.call(node.childNodes, walk).join('');
      if (t === 'strong' || t === 'b') return '**' + inner + '**';
      if (t === 'em' || t === 'i') return '*' + inner + '*';
      if (t === 'u') return inner;
      if (t === 's' || t === 'del') return '~~' + inner + '~~';
      if (t === 'code') return '`' + inner + '`';
      if (t === 'a') return '[' + inner + '](' + (node.getAttribute('href') || '') + ')';
      if (t === 'img') return '![](' + (node.getAttribute('src') || '') + ')';
      if (t === 'h1') return '# ' + inner + '\n\n';
      if (t === 'h2') return '## ' + inner + '\n\n';
      if (t === 'h3') return '### ' + inner + '\n\n';
      if (t === 'h4') return '#### ' + inner + '\n\n';
      if (t === 'blockquote') return '> ' + inner.trim() + '\n\n';
      if (t === 'pre') return '```\n' + inner + '\n```\n\n';
      if (t === 'li') return '- ' + inner + '\n';
      if (t === 'hr') return '\n---\n';
      if (t === 'br') return '\n';
      if (t === 'p' || t === 'div') return inner + '\n\n';
      return inner;
    }
    return walk(d).replace(/\n{3,}/g, '\n\n').trim();
  }

  function emptyHtml(raw) {
    return !raw || raw === '<p><br></p>' || raw === '<p></p>';
  }

  function debounce(fn, ms) {
    var t;
    return function () {
      var ctx = this, args = arguments;
      clearTimeout(t);
      t = setTimeout(function () { fn.apply(ctx, args); }, ms);
    };
  }

  function rAFThrottle(fn) {
    var scheduled = false, lastArgs;
    return function () {
      lastArgs = arguments;
      if (scheduled) return;
      scheduled = true;
      requestAnimationFrame(function () {
        scheduled = false;
        fn.apply(null, lastArgs);
      });
    };
  }

  function waitForQuill(cb, attempt) {
    if (typeof Quill !== 'undefined') { cb(); return; }
    if ((attempt || 0) > 80) {
      console.error('[RazorRichText] Quill.js is not loaded. Call @Html.RenderRichTextAssets() in your layout.');
      return;
    }
    setTimeout(function () { waitForQuill(cb, (attempt || 0) + 1); }, 50);
  }

  function insertImage(quill, url) {
    var range = quill.getSelection(true);
    quill.insertEmbed(range ? range.index : 0, 'image', url, 'user');
  }

  function uploadFile(cfg, file, quill) {
    if (!file) return;
    if (cfg.maxImgBytes > 0 && file.size > cfg.maxImgBytes) {
      alert('Image too large. Max: ' + (cfg.maxImgBytes / 1048576).toFixed(1) + ' MB');
      return;
    }
    var fd = new FormData();
    fd.append('file', file);
    fetch(cfg.imageUploadUrl, { method: 'POST', body: fd, credentials: 'same-origin' })
      .then(function (r) { return r.json(); })
      .then(function (d) {
        if (!d.url) throw new Error('No url in response');
        insertImage(quill, d.url);
      })
      .catch(function (e) { console.error('[RazorRichText] Upload failed:', e); });
  }

  function mount(cfg) {
    waitForQuill(function () {
      registerBlots();
      var wrapper = document.getElementById(cfg.wrapperId);
      var editorEl = document.getElementById(cfg.editorDivId);
      var inputEl = document.getElementById(cfg.inputId);
      if (!editorEl || !inputEl) return;

      var quill = new Quill('#' + cfg.editorDivId, {
        theme: cfg.theme,
        placeholder: cfg.placeholder,
        readOnly: cfg.readOnly,
        bounds: wrapper || document.body,
        modules: {
          toolbar: cfg.toolbar,
          history: { delay: 400, maxStack: 80, userOnly: true },
          clipboard: { matchVisual: false },
          keyboard: { bindings: {} }
        }
      });

      if (cfg.initialValue) {
        quill.clipboard.dangerouslyPasteHTML(0, cfg.initialValue, 'silent');
      }
      quill.root.setAttribute('spellcheck', cfg.spellCheck ? 'true' : 'false');
      quill.root.setAttribute('aria-multiline', 'true');
      quill.root.setAttribute('role', 'textbox');

      function getContent() {
        var raw = quill.root.innerHTML;
        switch (cfg.outputFormat) {
          case 'delta': return JSON.stringify(quill.getContents());
          case 'plaintext': return quill.getText().replace(/\n$/, '');
          case 'markdown': return emptyHtml(raw) ? '' : htmlToMarkdown(raw);
          default: return emptyHtml(raw) ? '' : raw;
        }
      }

      function syncToInput() {
        inputEl.value = getContent();
      }

      var updateCounters = rAFThrottle(function () {
        var text = quill.getText();
        var chars = Math.max(0, text.length - 1);
        var words = text.trim() === '' ? 0 : text.trim().split(/\s+/).filter(Boolean).length;
        var mins = Math.max(1, Math.round(words / 200));
        var charEl = document.getElementById(cfg.editorId + '_charcount');
        if (charEl) {
          var cur = charEl.querySelector('.rte-current');
          if (cur) cur.textContent = chars.toLocaleString();
          charEl.classList.toggle('rte-over-limit', cfg.maxLen > 0 && chars > cfg.maxLen);
        }
        var wdEl = document.getElementById(cfg.editorId + '_wordcount');
        if (wdEl) wdEl.textContent = words + (words === 1 ? ' word' : ' words');
        var stWords = document.getElementById(cfg.editorId + '_st_words');
        if (stWords) stWords.textContent = words + (words === 1 ? ' word' : ' words');
        var stChars = document.getElementById(cfg.editorId + '_st_chars');
        if (stChars) stChars.textContent = chars.toLocaleString() + ' chars';
        var stRead = document.getElementById(cfg.editorId + '_st_read');
        if (stRead) stRead.textContent = words === 0 ? '0 min read' : mins + ' min read';
        var status = document.getElementById(cfg.editorId + '_status');
        if (status) status.classList.toggle('rte-over-limit', cfg.maxLen > 0 && chars > cfg.maxLen);
      });

      if (cfg.maxLen > 0) {
        quill.on('text-change', function (delta, old, source) {
          if (source !== 'user') return;
          var len = quill.getText().length - 1;
          if (len > cfg.maxLen) quill.deleteText(cfg.maxLen, len - cfg.maxLen, 'silent');
        });
      }

      var notifyChange = debounce(function () {
        if (cfg.onChange && typeof global[cfg.onChange] === 'function') {
          global[cfg.onChange](quill.root.innerHTML, quill, cfg.editorId);
        }
      }, 120);

      quill.on('text-change', function () {
        syncToInput();
        updateCounters();
        notifyChange();
      });

      var toolbar = document.getElementById(cfg.editorId + '_toolbar');
      if (toolbar) {
        var undoBtn = toolbar.querySelector('.ql-undo');
        if (undoBtn) undoBtn.addEventListener('click', function () { quill.history.undo(); });
        var redoBtn = toolbar.querySelector('.ql-redo');
        if (redoBtn) redoBtn.addEventListener('click', function () { quill.history.redo(); });

        var hrBtn = toolbar.querySelector('.ql-hr');
        if (hrBtn) {
          hrBtn.addEventListener('click', function () {
            var range = quill.getSelection(true);
            var index = range ? range.index : quill.getLength();
            quill.clipboard.dangerouslyPasteHTML(index, '<p><hr></p>', 'user');
          });
        }

        var fsBtn = toolbar.querySelector('.ql-fullscreen');
        if (fsBtn) {
          fsBtn.addEventListener('click', function () {
            var isFs = wrapper.classList.toggle('rte-fullscreen');
            fsBtn.setAttribute('title', isFs ? 'Exit fullscreen' : 'Toggle fullscreen');
            fsBtn.setAttribute('aria-pressed', isFs ? 'true' : 'false');
            quill.update();
          });
          document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && wrapper.classList.contains('rte-fullscreen')) {
              wrapper.classList.remove('rte-fullscreen');
              fsBtn.setAttribute('title', 'Toggle fullscreen');
              fsBtn.setAttribute('aria-pressed', 'false');
              quill.update();
            }
          });
        }

        var srcBtn = toolbar.querySelector('.ql-source-toggle');
        if (srcBtn) {
          srcBtn.addEventListener('click', function () {
            var sa = document.getElementById(cfg.editorId + '_source');
            if (!sa) {
              sa = document.createElement('textarea');
              sa.id = cfg.editorId + '_source';
              sa.className = 'rte-source-editor';
              sa.setAttribute('aria-label', 'HTML source');
              editorEl.insertAdjacentElement('afterend', sa);
            }
            var showing = sa.style.display === 'block';
            if (showing) {
              quill.root.innerHTML = sa.value;
              sa.style.display = 'none';
              editorEl.style.display = '';
              srcBtn.classList.remove('ql-active');
              syncToInput();
              updateCounters();
            } else {
              sa.value = quill.root.innerHTML;
              sa.style.display = 'block';
              editorEl.style.display = 'none';
              srcBtn.classList.add('ql-active');
            }
          });
        }

        var findBtn = toolbar.querySelector('.ql-find');
        var findBar = document.getElementById(cfg.editorId + '_findbar');
        if (findBtn && findBar) {
          var findInput = findBar.querySelector('.rte-find-q');
          var replaceInput = findBar.querySelector('.rte-find-r');
          function nextMatch() {
            var q = (findInput.value || '').toLowerCase();
            if (!q) return;
            var text = quill.getText().toLowerCase();
            var start = (quill.getSelection() || { index: 0 }).index + 1;
            var i = text.indexOf(q, start);
            if (i < 0) i = text.indexOf(q);
            if (i >= 0) quill.setSelection(i, q.length, 'user');
          }
          findBtn.addEventListener('click', function () {
            findBar.classList.toggle('rte-open');
            findBar.hidden = !findBar.classList.contains('rte-open');
            if (findBar.classList.contains('rte-open')) findInput.focus();
          });
          findBar.querySelector('.rte-find-next').addEventListener('click', nextMatch);
          findBar.querySelector('.rte-find-replace').addEventListener('click', function () {
            var sel = quill.getSelection();
            if (!sel || !sel.length) { nextMatch(); sel = quill.getSelection(); }
            if (sel && sel.length) {
              quill.deleteText(sel.index, sel.length, 'user');
              quill.insertText(sel.index, replaceInput.value || '', 'user');
            }
          });
          findBar.querySelector('.rte-find-close').addEventListener('click', function () {
            findBar.classList.remove('rte-open');
            findBar.hidden = true;
          });
          findInput.addEventListener('keydown', function (e) {
            if (e.key === 'Enter') { e.preventDefault(); nextMatch(); }
            if (e.key === 'Escape') { findBar.classList.remove('rte-open'); findBar.hidden = true; }
          });
        }
      }

      if (cfg.allowImages && cfg.imageUploadUrl) {
        var tb = quill.getModule('toolbar');
        if (tb) {
          tb.addHandler('image', function () {
            var fi = document.createElement('input');
            fi.type = 'file';
            fi.accept = cfg.acceptTypes;
            fi.click();
            fi.onchange = function () { uploadFile(cfg, fi.files && fi.files[0], quill); };
          });
        }
        quill.root.addEventListener('paste', function (e) {
          var items = e.clipboardData && e.clipboardData.items;
          if (!items) return;
          for (var i = 0; i < items.length; i++) {
            if (items[i].type.indexOf('image') === 0) {
              e.preventDefault();
              uploadFile(cfg, items[i].getAsFile(), quill);
              break;
            }
          }
        });
      }

      if (cfg.cleanPaste) {
        quill.clipboard.addMatcher(Node.ELEMENT_NODE, function (node, delta) {
          if (!node || !node.style) return delta;
          var style = (node.getAttribute('style') || '');
          if (style.indexOf('mso-') >= 0 || (node.className && String(node.className).indexOf('Mso') >= 0)) {
            delta.ops.forEach(function (op) {
              if (op.attributes) {
                delete op.attributes.color;
                delete op.attributes.background;
                delete op.attributes.font;
              }
            });
          }
          return delta;
        });
      }

      var lsKey = 'rte_autosave_' + cfg.editorId;
      var persist = debounce(function () {
        if (!cfg.autoSave) return;
        try {
          localStorage.setItem(lsKey, quill.root.innerHTML);
          var dot = document.getElementById(cfg.editorId + '_saved');
          if (dot) {
            dot.classList.add('rte-saved');
            setTimeout(function () { dot.classList.remove('rte-saved'); }, 1200);
          }
        } catch (e) { }
      }, cfg.autoSaveMs || 2000);

      if (cfg.autoSave) {
        if (!cfg.initialValue) {
          try {
            var saved = localStorage.getItem(lsKey);
            if (saved) { quill.root.innerHTML = saved; syncToInput(); }
          } catch (e) { }
        }
        quill.on('text-change', persist);
      }

      attachModern(cfg, quill, wrapper);

      global.__rte = global.__rte || {};
      global.__rte[cfg.editorId] = quill;

      if (wrapper) {
        var form = wrapper.closest('form');
        if (form) {
          form.addEventListener('submit', function () {
            syncToInput();
            if (cfg.autoSave) {
              try { localStorage.removeItem(lsKey); } catch (e) { }
            }
          }, { capture: true });
        }
      }

      if (cfg.onReady && typeof global[cfg.onReady] === 'function') {
        global[cfg.onReady](quill, cfg.editorId);
      }
      syncToInput();
      updateCounters();
      if (cfg.modulesUrl && (cfg.modules & 1 || cfg.mentionUrl || cfg.aiUrl || cfg.collabUrl)) {
        loadModules(cfg.modulesUrl, function () {
          if (global.RazorRichTextModules) global.RazorRichTextModules.bind(cfg, quill, wrapper);
        });
      }
    });
  }

  function loadModules(url, cb) {
    if (global.RazorRichTextModules) { cb(); return; }
    var s = document.createElement('script');
    s.src = url;
    s.onload = cb;
    document.head.appendChild(s);
  }

  function attachModern(cfg, quill, wrapper) {
    if (!wrapper) return;
    if (cfg.dirRtl) quill.root.setAttribute('dir', 'rtl');
    if (cfg.markdown !== false) bindMarkdown(quill);
    if (cfg.slash !== false) bindSlash(cfg, quill, wrapper);
    if (cfg.bubble) bindBubble(quill, wrapper);
    if (cfg.imageResize !== false) bindImageResize(quill);
    bindDrop(cfg, quill, wrapper);
    bindUnobtrusive(cfg);
    var tbl = wrapper.querySelector('.ql-table-insert');
    if (tbl) tbl.addEventListener('click', function () { insertTable(quill); });
  }

  function bindMarkdown(quill) {
    quill.keyboard.addBinding({ key: ' ', handler: function (range) {
      var line = quill.getLine(range.index);
      if (!line || !line[0]) return true;
      var text = quill.getText(range.index - (line[1] || 0), line[1] || 0);
      var map = { '# ': 1, '## ': 2, '### ': 3, '- ': 'bullet', '* ': 'bullet', '1. ': 'ordered', '> ': 'blockquote', '```': 'code-block' };
      for (var k in map) {
        if (text === k || text.endsWith('\n' + k) || text.trimStart() === k.trim()) {
          var start = range.index - k.length;
          if (start < 0) continue;
          quill.deleteText(start, k.length, 'user');
          var v = map[k];
          if (typeof v === 'number') quill.formatLine(start, 1, 'header', v, 'user');
          else if (v === 'blockquote' || v === 'code-block') quill.formatLine(start, 1, v, true, 'user');
          else quill.formatLine(start, 1, 'list', v, 'user');
          return false;
        }
      }
      return true;
    }});
  }

  function bindSlash(cfg, quill, wrapper) {
    var menu = document.createElement('div');
    menu.className = 'rte-slash';
    menu.hidden = true;
    wrapper.appendChild(menu);
    var items = [
      { t: 'Heading 1', run: function () { quill.format('header', 1); } },
      { t: 'Heading 2', run: function () { quill.format('header', 2); } },
      { t: 'Quote', run: function () { quill.format('blockquote', true); } },
      { t: 'Code', run: function () { quill.format('code-block', true); } },
      { t: 'Bullet list', run: function () { quill.format('list', 'bullet'); } },
      { t: 'Numbered list', run: function () { quill.format('list', 'ordered'); } },
      { t: 'Table', run: function () { insertTable(quill); } },
      { t: 'Divider', run: function () { var i = (quill.getSelection() || {}).index || 0; quill.clipboard.dangerouslyPasteHTML(i, '<hr>'); } }
    ];
    (cfg.snippets || []).forEach(function (s) {
      items.push({ t: s.label, run: function () {
        var i = (quill.getSelection() || {}).index || 0;
        quill.clipboard.dangerouslyPasteHTML(i, s.html || '');
      }});
    });
    quill.on('text-change', function (delta, old, source) {
      if (source !== 'user') return;
      var sel = quill.getSelection();
      if (!sel) { menu.hidden = true; return; }
      var ch = quill.getText(Math.max(0, sel.index - 1), 1);
      if (ch === '/') {
        menu.innerHTML = '';
        items.forEach(function (it) {
          var b = document.createElement('button');
          b.type = 'button';
          b.textContent = it.t;
          b.onclick = function () {
            var s = quill.getSelection();
            if (s) quill.deleteText(s.index - 1, 1, 'user');
            it.run();
            menu.hidden = true;
          };
          menu.appendChild(b);
        });
        menu.hidden = false;
        var bnds = quill.getBounds(sel.index);
        menu.style.left = Math.max(8, bnds.left) + 'px';
        menu.style.top = (bnds.top + bnds.height + 8) + 'px';
      } else menu.hidden = true;
    });
  }

  function insertTable(quill) {
    var html = '<table class="rte-table"><thead><tr><th> </th><th> </th><th> </th></tr></thead><tbody><tr><td> </td><td> </td><td> </td></tr><tr><td> </td><td> </td><td> </td></tr></tbody></table>';
    var i = (quill.getSelection(true) || {}).index || 0;
    quill.clipboard.dangerouslyPasteHTML(i, html, 'user');
  }

  function bindBubble(quill, wrapper) {
    var bar = document.createElement('div');
    bar.className = 'rte-bubble';
    bar.hidden = true;
    [['B', 'bold'], ['I', 'italic'], ['U', 'underline'], ['S', 'strike'], ['Link', 'link']].forEach(function (pair) {
      var b = document.createElement('button');
      b.type = 'button';
      b.textContent = pair[0];
      b.onclick = function () {
        if (pair[1] === 'link') {
          var url = prompt('URL');
          if (url) quill.format('link', url);
        } else quill.format(pair[1], !quill.getFormat()[pair[1]]);
      };
      bar.appendChild(b);
    });
    wrapper.appendChild(bar);
    quill.on('selection-change', function (range) {
      if (!range || !range.length) { bar.hidden = true; return; }
      var bnds = quill.getBounds(range.index, range.length);
      bar.hidden = false;
      bar.style.left = Math.max(8, bnds.left) + 'px';
      bar.style.top = Math.max(4, bnds.top - 40) + 'px';
    });
  }

  function bindImageResize(quill) {
    quill.root.addEventListener('click', function (e) {
      var img = e.target && e.target.tagName === 'IMG' ? e.target : null;
      quill.root.querySelectorAll('img.rte-img-resize').forEach(function (n) { n.classList.remove('rte-img-resize'); });
      if (!img) return;
      img.classList.add('rte-img-resize');
      img.style.maxWidth = '100%';
    });
    quill.root.addEventListener('wheel', function (e) {
      var img = e.target && e.target.tagName === 'IMG' && e.target.classList.contains('rte-img-resize') ? e.target : null;
      if (!img || !e.shiftKey) return;
      e.preventDefault();
      var w = img.clientWidth + (e.deltaY > 0 ? -12 : 12);
      img.setAttribute('width', String(Math.max(80, Math.min(900, w))));
    }, { passive: false });
  }

  function bindDrop(cfg, quill, wrapper) {
    wrapper.addEventListener('dragover', function (e) { e.preventDefault(); });
    wrapper.addEventListener('drop', function (e) {
      var file = e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files[0];
      if (!file || file.type.indexOf('image') !== 0) return;
      e.preventDefault();
      if (cfg.allowImages && cfg.imageUploadUrl) {
        var fd = new FormData();
        fd.append('file', file);
        fetch(cfg.imageUploadUrl, { method: 'POST', body: fd, credentials: 'same-origin' })
          .then(function (r) { return r.json(); })
          .then(function (d) { if (d.url) quill.insertEmbed(quill.getSelection(true).index, 'image', d.url, 'user'); });
      }
    });
  }

  function bindUnobtrusive(cfg) {
    if (!global.jQuery || !global.jQuery.validator) return;
    global.jQuery.validator.addMethod('requiredrichtext', function (value) {
      return !!(value && value.replace(/<[^>]+>/g, '').replace(/&nbsp;/g, ' ').trim());
    });
    if (global.jQuery.validator.unobtrusive)
      global.jQuery.validator.unobtrusive.adapters.addBool('requiredrichtext');
  }

  global.RazorRichText = { mount: mount, htmlToMarkdown: htmlToMarkdown, htmlToPlain: htmlToPlain, insertTable: insertTable };
})(window);
