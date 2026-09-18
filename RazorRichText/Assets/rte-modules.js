(function (global) {
  'use strict';
  if (global.RazorRichTextModules) return;

  function bind(cfg, quill, wrapper) {
    if (cfg.mentionUrl) bindMentions(cfg, quill, wrapper);
    if (cfg.aiUrl) bindAi(cfg, quill, wrapper);
    if (cfg.collabUrl) bindCollab(cfg, quill);
    if (cfg.comments) bindComments(cfg, quill, wrapper);
  }

  function bindMentions(cfg, quill, wrapper) {
    var box = document.createElement('div');
    box.className = 'rte-mention';
    box.hidden = true;
    wrapper.appendChild(box);
    var timer;
    quill.on('text-change', function () {
      var sel = quill.getSelection();
      if (!sel) return;
      var prefix = quill.getText(Math.max(0, sel.index - 20), 20);
      var m = prefix.match(/@([A-Za-z0-9_.-]*)$/);
      if (!m) { box.hidden = true; return; }
      clearTimeout(timer);
      timer = setTimeout(function () {
        fetch(cfg.mentionUrl + (cfg.mentionUrl.indexOf('?') >= 0 ? '&' : '?') + 'q=' + encodeURIComponent(m[1]), { credentials: 'same-origin' })
          .then(function (r) { return r.json(); })
          .then(function (rows) {
            box.innerHTML = '';
            (rows || []).slice(0, 8).forEach(function (row) {
              var label = row.label || row.name || row.id;
              var b = document.createElement('button');
              b.type = 'button';
              b.textContent = label;
              b.onclick = function () {
                var s = quill.getSelection();
                if (s) quill.deleteText(s.index - m[0].length, m[0].length, 'user');
                quill.insertText(quill.getSelection(true).index, '@' + label + ' ', 'user');
                box.hidden = true;
              };
              box.appendChild(b);
            });
            box.hidden = box.childNodes.length === 0;
          }).catch(function () { box.hidden = true; });
      }, 120);
    });
  }

  function bindAi(cfg, quill, wrapper) {
    var btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'rte-ai-btn';
    btn.textContent = 'Rewrite';
    btn.style.position = 'absolute';
    btn.style.right = '8px';
    btn.style.bottom = '28px';
    wrapper.appendChild(btn);
    btn.onclick = function () {
      var html = quill.root.innerHTML;
      fetch(cfg.aiUrl, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'same-origin',
        body: JSON.stringify({ html: html })
      }).then(function (r) { return r.json(); })
        .then(function (d) {
          if (d && d.html) quill.clipboard.dangerouslyPasteHTML(d.html, 'silent');
        });
    };
  }

  function bindCollab(cfg, quill) {
    if (!global.signalR || !global.signalR.HubConnectionBuilder) return;
    var conn = new global.signalR.HubConnectionBuilder().withUrl(cfg.collabUrl).withAutomaticReconnect().build();
    conn.on('rteDelta', function (html) {
      if (typeof html === 'string' && html !== quill.root.innerHTML)
        quill.root.innerHTML = html;
    });
    conn.start().then(function () {
      quill.on('text-change', function (d, o, source) {
        if (source !== 'user') return;
        conn.invoke('BroadcastHtml', quill.root.innerHTML).catch(function () { });
      });
    }).catch(function () { });
  }

  function bindComments(cfg, quill, wrapper) {
    quill.on('selection-change', function (range) {
      if (!range || !range.length) return;
      if (cfg.onComment && typeof global[cfg.onComment] === 'function')
        global[cfg.onComment](quill.getText(range.index, range.length), range, cfg.editorId);
    });
  }

  global.RazorRichTextModules = { bind: bind };
})(window);
