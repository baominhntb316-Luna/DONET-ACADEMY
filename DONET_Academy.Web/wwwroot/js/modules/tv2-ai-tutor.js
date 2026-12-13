// ========================================================
// DONET ACADEMY — TV2 AI TUTOR (giao diện chat kiểu trợ lý AI)
// - Hỏi bằng chữ và/hoặc tối đa 3 ảnh (đính kèm, dán Ctrl+V, kéo thả). Ảnh được thu nhỏ trong trình duyệt trước khi gửi.
// - Nhiều cuộc trò chuyện, lưu trong localStorage của trình duyệt (tách theo tài khoản), tối đa 30 cuộc.
// - Mỗi cuộc trò chuyện là MỘT môn: AI tự nhận môn; ô "Ưu tiên môn" chỉ để định hướng câu hỏi dễ nhầm.
//   Hỏi sang môn khác giữa chừng → câu đó được chuyển sang cuộc trò chuyện mới của môn đó (lịch sử từng môn tách riêng).
// - AI nhớ 6 lượt hỏi–đáp gần nhất của cuộc trò chuyện đang mở (chỉ gửi lại chữ, không gửi lại ảnh cũ).
// - Mỗi tin nhắn (kể cả kèm ảnh) tính 1 lượt QuotaAI. Câu trả lời dự phòng (AI bận) không bị trừ lượt, không lưu vào ngữ cảnh.
// - Nội dung AI chỉ được chèn bằng text node / <strong> / <em> (không innerHTML) để tránh XSS.
// ========================================================
(function () {
  const mascot = '/images/mascot_oriole.png';
  const MAX_TURNS = 6;          // khớp Tv2Rules.SoLuotNhoAiToiDa
  const MAX_IMAGES = 3;         // khớp Tv2Rules.SoAnhAiToiDa
  const MAX_CONVS = 30;
  const MAX_MESSAGES = 80;
  const MAX_SIDE = 1600;        // cạnh dài tối đa của ảnh gửi AI
  const THUMB_SIDE = 220;       // ảnh thu nhỏ lưu trong lịch sử
  const MAX_FILE_BYTES = 15 * 1024 * 1024;

  const SUGGESTIONS = {
    '': [
      ['Bán kính mặt cầu lăng trụ', 'Công thức tính nhanh bán kính mặt cầu ngoại tiếp lăng trụ đứng'],
      ['Quy đổi este peptit', 'Phương pháp quy đổi Este peptit điểm 9+'],
      ['Công thức dao động cơ', 'Cách nhớ nhanh các công thức dao động điều hòa']
    ],
    'Toán học': [
      ['Đạo hàm hợp', 'Cách tính đạo hàm của hàm hợp, cho ví dụ có lời giải'],
      ['Cực trị hàm số', 'Các bước tìm cực trị của hàm số bậc ba'],
      ['Mặt cầu ngoại tiếp', 'Công thức tính nhanh bán kính mặt cầu ngoại tiếp lăng trụ đứng']
    ],
    'Vật lí': [
      ['Dao động điều hòa', 'Cách nhớ nhanh các công thức dao động điều hòa'],
      ['Định luật II Newton', 'Giải thích định luật II Newton kèm một bài tập ví dụ'],
      ['Mạch RLC', 'Cách tính tổng trở và độ lệch pha trong mạch RLC nối tiếp']
    ],
    'Hóa học': [
      ['Quy đổi este peptit', 'Phương pháp quy đổi Este peptit điểm 9+'],
      ['Cân bằng phản ứng', 'Cách cân bằng phản ứng oxi hóa khử bằng phương pháp thăng bằng electron'],
      ['Bảo toàn khối lượng', 'Khi nào dùng định luật bảo toàn khối lượng, cho ví dụ']
    ],
    'Sinh học': [
      ['Lai một cặp tính trạng', 'Viết sơ đồ lai một cặp tính trạng trội hoàn toàn và tỉ lệ kiểu hình'],
      ['Nhân đôi ADN', 'Trình bày cơ chế nhân đôi ADN ngắn gọn'],
      ['Đột biến gen', 'Phân biệt các dạng đột biến điểm']
    ],
    'Ngữ văn': [
      ['Nghị luận xã hội 200 chữ', 'Dàn ý đoạn văn nghị luận xã hội 200 chữ về tinh thần tự học'],
      ['Phân tích thơ', 'Các bước phân tích một đoạn thơ trong đề thi THPT'],
      ['Mở bài ấn tượng', 'Gợi ý 3 cách viết mở bài gián tiếp cho bài văn nghị luận văn học']
    ],
    'Tiếng Anh': [
      ['Câu điều kiện', 'Phân biệt câu điều kiện loại 1, 2, 3 kèm ví dụ'],
      ['Mệnh đề quan hệ', 'Khi nào dùng who, which, that, whose trong mệnh đề quan hệ'],
      ['Thì hiện tại hoàn thành', 'Cách dùng thì hiện tại hoàn thành và dấu hiệu nhận biết']
    ]
  };

  let app, area, input, sendBtn, attachBtn, fileInput, subjectSel, preview, convList;
  let storageKey = 'donet.aiTutor.v1';
  let state = { currentId: null, convs: [] };
  let pending = [];             // ảnh chờ gửi: { mime, base64, thumb }
  let sending = false;
  let quotaExhausted = false;

  // ---------- Lưu trữ ----------
  function load() {
    try {
      const raw = localStorage.getItem(storageKey);
      const data = raw ? JSON.parse(raw) : null;
      if (data && Array.isArray(data.convs)) state = { currentId: data.currentId || null, convs: data.convs };
      // Dữ liệu bản cũ chưa có "preferred" (môn ưu tiên) → lấy theo môn của cuộc trò chuyện.
      state.convs.forEach(function (c) { if (c.preferred === undefined) c.preferred = c.subject || ''; });
    } catch { state = { currentId: null, convs: [] }; }
  }

  function save() {
    state.convs.sort(function (a, b) { return (b.updatedAt || 0) - (a.updatedAt || 0); });
    if (state.convs.length > MAX_CONVS) state.convs = state.convs.slice(0, MAX_CONVS);
    for (let i = 0; i < 5; i++) {
      try { localStorage.setItem(storageKey, JSON.stringify(state)); return; }
      catch {
        // Hết dung lượng: bỏ ảnh thu nhỏ của cuộc cũ nhất, rồi bỏ hẳn cuộc cũ nhất.
        const oldest = state.convs[state.convs.length - 1];
        if (!oldest || oldest.id === state.currentId) return;
        const hasThumbs = oldest.messages.some(function (m) { return m.thumbs && m.thumbs.length; });
        if (hasThumbs) oldest.messages.forEach(function (m) { delete m.thumbs; });
        else state.convs.pop();
      }
    }
  }

  function newId() { return Date.now().toString(36) + Math.random().toString(36).slice(2, 7); }

  function current() {
    return state.convs.find(function (c) { return c.id === state.currentId; }) || null;
  }

  // subject = môn của cuộc trò chuyện (chốt theo ưu tiên hoặc môn AI nhận ra ở câu đầu); preferred = lựa chọn ở ô "Ưu tiên môn".
  function createConversation(preferred, subject) {
    const conv = { id: newId(), title: 'Cuộc trò chuyện mới', subject: subject || preferred || '', preferred: preferred || '', updatedAt: Date.now(), messages: [] };
    state.convs.unshift(conv);
    state.currentId = conv.id;
    save();
    return conv;
  }

  // ---------- Hiển thị ----------
  function renderAiText(el, text) {
    const lines = String(text || '').replace(/\r/g, '').split('\n')
      .filter(function (l) { return !/^\s*(-{3,}|\*{3,}|_{3,})\s*$/.test(l); });
    lines.forEach(function (line, i) {
      if (i > 0) el.appendChild(document.createTextNode('\n'));
      line = line.replace(/^\s{0,3}#{1,6}\s+/, '').replace(/^(\s*)[*-]\s+/, '$1• ').replace(/`([^`]+)`/g, '$1');
      // **đậm** → <strong>; *nghiêng* hoặc _nghiêng_ → <em>. Dấu * đứng cạnh khoảng trắng (phép nhân "a * b") giữ nguyên.
      line.split(/(\*\*[^*]+\*\*)/g).forEach(function (part) {
        if (/^\*\*[^*]+\*\*$/.test(part)) {
          const b = document.createElement('strong');
          b.textContent = part.slice(2, -2);
          el.appendChild(b);
          return;
        }
        appendEmphasis(el, part);
      });
    });
  }


  // *nghiêng* / _nghiêng_ → <em>. Tách chuỗi giống hệt split(/((?:^|(?<=[…]))[*_]…[*_](?=…))/) trước đây nhưng KHÔNG dùng
  // regex lookbehind (?<=…): Safari/iOS trước 16.4 báo lỗi cú pháp và cả file không chạy. Ký tự đứng trước được bắt vào nhóm 1
  // rồi trả lại thành chữ thường. Mỗi mảnh vẫn xét như cũ: bắt đầu và kết thúc bằng cùng ký tự * hoặc _ thì in nghiêng.
  function appendEmphasis(el, text) {
    const re = /(^|[\s(“"'.,:;])([*_](?=\S)[^*_\n]*?\S[*_])(?=$|[\s).,:;!?”"'])/g;
    const parts = [];
    let last = 0, m;
    while ((m = re.exec(text)) !== null) {
      const start = m.index + m[1].length;
      parts.push(text.slice(last, start), m[2]);
      last = start + m[2].length;
      re.lastIndex = last;
    }
    parts.push(text.slice(last));
    parts.forEach(function (seg) {
      if (!seg) return;
      if (/^[*_]\S[\s\S]*\S[*_]$|^[*_]\S[*_]$/.test(seg) && seg[0] === seg[seg.length - 1]) {
        const i = document.createElement('em');
        i.textContent = seg.slice(1, -1);
        el.appendChild(i);
      } else {
        el.appendChild(document.createTextNode(seg));
      }
    });
  }

  function scrollToBottom() { area.scrollTop = area.scrollHeight; }

  function openImage(src) {
    const img = document.getElementById('aiImageModalImg');
    const modalEl = document.getElementById('aiImageModal');
    if (!img || !modalEl || !window.bootstrap) return;
    img.src = src;
    window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
  }

  function appendStudent(text, thumbs) {
    const row = document.createElement('div');
    row.className = 'align-self-end tv2-chat-row d-flex flex-column align-items-end';
    if (thumbs && thumbs.length) {
      const imgs = document.createElement('div');
      imgs.className = 'tv2-ai-imgs justify-content-end';
      thumbs.forEach(function (t) {
        const im = document.createElement('img');
        im.src = t; im.alt = 'Ảnh đính kèm';
        im.addEventListener('click', function () { openImage(t); });
        imgs.appendChild(im);
      });
      row.appendChild(imgs);
    }
    if (text) {
      const bubble = document.createElement('div');
      bubble.className = 'tv2-ai-bubble-me small';
      bubble.style.whiteSpace = 'pre-line';
      bubble.textContent = text;
      row.appendChild(bubble);
    }
    area.appendChild(row);
    scrollToBottom();
  }

  function appendAi(text, isFallback, withTools, subject) {
    const row = document.createElement('div');
    row.className = 'd-flex gap-3 align-items-start tv2-chat-row';
    const img = document.createElement('img');
    img.src = mascot; img.alt = 'AI'; img.width = 36; img.height = 36;
    img.className = 'rounded-circle border bg-white p-1 flex-shrink-0';
    const wrap = document.createElement('div');
    const bubble = document.createElement('div');
    bubble.className = 'tv2-ai-bubble-ai';
    const name = document.createElement('div');
    name.className = 'fw-bold small mb-1 ' + (isFallback ? 'text-muted' : 'text-warning');
    name.textContent = isFallback ? 'Bé Chim Hoàng Anh AI (tạm thời bận)' : 'Bé Chim Hoàng Anh AI';
    if (subject && !isFallback) {
      const tag = document.createElement('span');
      tag.className = 'badge bg-light text-secondary border fw-normal ms-2';
      tag.textContent = subject;
      name.appendChild(tag);
    }
    const body = document.createElement('div');
    body.className = 'small text-dark';
    body.style.whiteSpace = 'pre-line';
    renderAiText(body, text);
    bubble.appendChild(name);
    bubble.appendChild(body);
    wrap.appendChild(bubble);
    if (withTools) {
      const tools = document.createElement('div');
      tools.className = 'tv2-ai-tools';
      const copy = document.createElement('button');
      copy.type = 'button';
      copy.textContent = '⧉ Sao chép';
      copy.addEventListener('click', function () {
        const done = function () { copy.textContent = '✓ Đã chép'; setTimeout(function () { copy.textContent = '⧉ Sao chép'; }, 1500); };
        if (navigator.clipboard) navigator.clipboard.writeText(body.textContent).then(done).catch(function () {});
      });
      tools.appendChild(copy);
      wrap.appendChild(tools);
    }
    row.appendChild(img);
    row.appendChild(wrap);
    area.appendChild(row);
    scrollToBottom();
    return row;
  }

  function appendNotice(text) {
    const row = document.createElement('div');
    row.className = 'text-center small tv2-chat-notice';
    const pill = document.createElement('span');
    pill.className = 'badge rounded-pill bg-light text-secondary border px-3 py-2 fw-normal';
    pill.textContent = text;
    row.appendChild(pill);
    area.appendChild(row);
    scrollToBottom();
  }

  function welcome(conv) {
    if (conv && conv.lessonId) {
      appendAi('Chào bạn! Mình là Bé Chim Hoàng Anh. Cuộc trò chuyện này gắn với bài "' + conv.lessonTitle + '" — ' +
        'mình sẽ giải thích bám sát nội dung bài. Bạn có thể nhờ tóm tắt bài, hỏi chỗ chưa hiểu hoặc xin câu hỏi tự kiểm tra nhé!', false, false);
      return;
    }
    const mon = conv && conv.subject ? 'môn ' + conv.subject : 'tự nhận môn';
    appendAi('Chào bạn! Mình là Bé Chim Hoàng Anh, gia sư AI của DONET Academy (' + mon + '). ' +
      'Bạn có thể gõ câu hỏi, hoặc bấm 📎 / dán ảnh để gửi ảnh đề bài hay bài làm — mình sẽ đọc và hướng dẫn từng bước nhé!', false, false);
  }

  function renderChat() {
    const conv = current();
    area.replaceChildren();
    welcome(conv);
    if (!conv) return;
    conv.messages.forEach(function (m) {
      if (m.role === 'user') appendStudent(m.text, m.thumbs);
      else if (m.role === 'notice') appendNotice(m.text);
      else appendAi(m.text, !!m.fallback, !m.fallback, m.subject);
    });
  }

  function renderList() {
    convList.replaceChildren();
    if (state.convs.length === 0) {
      const empty = document.createElement('div');
      empty.className = 'small text-muted p-2';
      empty.textContent = 'Chưa có cuộc trò chuyện nào.';
      convList.appendChild(empty);
      return;
    }
    state.convs.forEach(function (c) {
      const item = document.createElement('div');
      item.className = 'tv2-ai-conv' + (c.id === state.currentId ? ' active' : '');
      item.title = c.title;
      const title = document.createElement('span');
      title.className = 'title';
      title.textContent = c.title;
      const tag = document.createElement('span');
      tag.className = 'badge bg-light text-secondary border fw-normal';
      tag.textContent = c.lessonId ? 'Bài học' : (c.subject || 'Tự nhận môn');
      const del = document.createElement('button');
      del.type = 'button';
      del.className = 'del';
      del.title = 'Xóa cuộc trò chuyện';
      del.textContent = '✕';
      del.addEventListener('click', function (e) {
        e.stopPropagation();
        if (!confirm('Xóa cuộc trò chuyện "' + c.title + '"?')) return;
        state.convs = state.convs.filter(function (x) { return x.id !== c.id; });
        if (state.currentId === c.id) state.currentId = state.convs.length ? state.convs[0].id : null;
        save(); syncSubject(); renderList(); renderChat();
      });
      item.addEventListener('click', function () {
        if (sending) return;
        state.currentId = c.id;
        save(); syncSubject(); renderList(); renderChat();
      });
      item.appendChild(title);
      item.appendChild(tag);
      item.appendChild(del);
      convList.appendChild(item);
    });
  }

  // Gợi ý riêng cho cuộc trò chuyện gắn với bài học.
  const LESSON_SUGGESTIONS = [
    ['Tóm tắt bài này', 'Tóm tắt ngắn gọn các ý chính của bài này'],
    ['Giải thích dễ hiểu', 'Giải thích lại kiến thức trọng tâm của bài này thật dễ hiểu, có ví dụ'],
    ['Câu hỏi tự kiểm tra', 'Cho mình 3 câu hỏi trắc nghiệm tự kiểm tra kiến thức bài này, kèm đáp án ở cuối']
  ];

  function renderSuggestions(subjectName) {
    const box = document.getElementById('aiSuggestList');
    if (!box) return;
    box.replaceChildren();
    const conv = current();
    (conv && conv.lessonId ? LESSON_SUGGESTIONS : (SUGGESTIONS[subjectName] || SUGGESTIONS[''])).forEach(function (item) {
      const b = document.createElement('button');
      b.type = 'button';
      b.className = 'btn-outline-donet py-1 px-3 small';
      b.textContent = item[0];
      b.addEventListener('click', function () {
        if (input.disabled) return;
        input.value = item[1];
        autosize();
        input.focus();
      });
      box.appendChild(b);
    });
  }

  function hasOption(value) {
    return [...subjectSel.options].some(function (o) { return o.value === value; });
  }

  function syncSubject() {
    const conv = current();
    const value = conv ? conv.preferred || '' : subjectSel.value;
    subjectSel.value = hasOption(value) ? value : '';
    const mon = conv && conv.subject ? conv.subject : subjectSel.value;
    renderSuggestions(mon);
    input.placeholder = (mon ? 'Hỏi về môn ' + mon : 'Nhập câu hỏi bất kỳ môn nào') +
      ', dán (Ctrl+V) hoặc kéo thả ảnh đề bài vào đây...';
  }

  function autosize() {
    input.style.height = 'auto';
    input.style.height = Math.min(input.scrollHeight, 180) + 'px';
  }

  // ---------- Ảnh ----------
  function readAsImage(file) {
    return new Promise(function (resolve, reject) {
      const url = URL.createObjectURL(file);
      const img = new Image();
      img.onload = function () { URL.revokeObjectURL(url); resolve(img); };
      img.onerror = function () { URL.revokeObjectURL(url); reject(new Error('bad')); };
      img.src = url;
    });
  }

  function drawJpeg(img, maxSide, quality) {
    const scale = Math.min(1, maxSide / Math.max(img.naturalWidth, img.naturalHeight));
    const w = Math.max(1, Math.round(img.naturalWidth * scale));
    const h = Math.max(1, Math.round(img.naturalHeight * scale));
    const canvas = document.createElement('canvas');
    canvas.width = w; canvas.height = h;
    const ctx = canvas.getContext('2d');
    ctx.fillStyle = '#fff';               // ảnh PNG trong suốt → nền trắng
    ctx.fillRect(0, 0, w, h);
    ctx.drawImage(img, 0, 0, w, h);
    return canvas.toDataURL('image/jpeg', quality);
  }

  async function addFiles(files) {
    for (const file of files) {
      if (pending.length >= MAX_IMAGES) { toast('Mỗi tin nhắn gửi tối đa ' + MAX_IMAGES + ' ảnh.'); break; }
      if (!/^image\/(jpeg|png|webp)$/.test(file.type)) { toast('Chỉ nhận ảnh JPG, PNG hoặc WEBP (ảnh HEIC của iPhone hãy chụp màn hình hoặc đổi sang JPG).'); continue; }
      if (file.size > MAX_FILE_BYTES) { toast('Ảnh quá lớn (tối đa 15MB).'); continue; }
      try {
        const img = await readAsImage(file);
        const full = drawJpeg(img, MAX_SIDE, 0.85);
        pending.push({ mime: 'image/jpeg', base64: full.split(',')[1], thumb: drawJpeg(img, THUMB_SIDE, 0.7) });
      } catch { toast('Không đọc được ảnh này.'); }
    }
    renderPreview();
  }

  function renderPreview() {
    preview.replaceChildren();
    preview.classList.toggle('d-none', pending.length === 0);
    pending.forEach(function (p, i) {
      const item = document.createElement('div');
      item.className = 'item';
      const im = document.createElement('img');
      im.src = p.thumb; im.alt = 'Ảnh ' + (i + 1);
      const rm = document.createElement('button');
      rm.type = 'button'; rm.className = 'rm'; rm.textContent = '✕'; rm.title = 'Bỏ ảnh';
      rm.addEventListener('click', function () { pending.splice(i, 1); renderPreview(); });
      item.appendChild(im); item.appendChild(rm);
      preview.appendChild(item);
    });
    attachBtn.disabled = quotaExhausted || pending.length >= MAX_IMAGES;
  }

  function toast(msg) {
    if (typeof window.showToast === 'function') window.showToast(msg, 'error'); else alert(msg);
  }

  // ---------- Quota ----------
  function updateQuota(quota) {
    if (!quota) return;
    document.getElementById('tv2QuotaUsed').textContent = quota.soLuotDaDung;
    document.getElementById('tv2QuotaLimit').textContent = quota.soLuotToiDaNgay;
    setExhausted(quota.soLuotConLai <= 0);
  }

  function setExhausted(value) {
    quotaExhausted = value;
    const out = document.getElementById('tv2QuotaOut');
    if (out) out.classList.toggle('d-none', !value);
    sendBtn.disabled = value || sending;
    input.disabled = value;
    attachBtn.disabled = value || pending.length >= MAX_IMAGES;
  }

  // ---------- Gửi ----------
  function buildHistory(conv) {
    return conv.messages
      .filter(function (m) { return (m.role === 'user' || m.role === 'model') && !m.fallback; })
      .map(function (m) {
        const extra = m.role === 'user' && m.imageCount ? ' [kèm ' + m.imageCount + ' ảnh]' : '';
        return { vaiTro: m.role, noiDung: (m.text || '') + extra };
      })
      .slice(-MAX_TURNS * 2);
  }

  async function send() {
    if (sending || quotaExhausted || !window.DonetApi) return;
    const question = input.value.trim();
    if (question.length < 2 && pending.length === 0) { toast('Hãy nhập câu hỏi (ít nhất 2 ký tự) hoặc đính kèm ảnh.'); return; }

    let conv = current();
    if (!conv) conv = createConversation(subjectSel.value);
    const images = pending.slice();
    const history = buildHistory(conv);

    sending = true;
    sendBtn.disabled = true;
    appendStudent(question, images.map(function (p) { return p.thumb; }));
    input.value = ''; autosize();
    pending = []; renderPreview();
    const typing = appendAi(images.length ? 'Đang đọc ảnh và suy nghĩ...' : 'Đang suy nghĩ...', true, false);
    const convId = conv.id;

    const token = window.DonetApi.getAntiForgeryToken(document.getElementById('tv2AiAntiforgeryForm') || document);
    const res = await window.DonetApi.post('/Student/AiTutor/Ask', {
      cauHoi: question || null,
      // Chỉ gửi môn còn trong danh sách (môn Admin đã ẩn vẫn có thể nằm trong cuộc trò chuyện cũ lưu trên trình duyệt).
      monHoc: [conv.subject, conv.preferred].find(function (m) { return m && hasOption(m); }) || null,
      lichSu: history,
      hinhAnh: images.map(function (p) { return { mimeType: p.mime, duLieuBase64: p.base64 }; }),
      maBaiHoc: conv.lessonId || null
    }, { token: token, toastOnError: false });

    typing.remove();
    sending = false;
    sendBtn.disabled = quotaExhausted;
    const target = state.convs.find(function (c) { return c.id === convId; });

    if (!res.ok || !res.data) {
      appendAi(res.error || 'Không thể gửi câu hỏi. Vui lòng thử lại.', true, false);
      if (res.status === 429) setExhausted(true);
      // Gửi lỗi: trả lại chữ và ảnh vào ô nhập để học sinh gửi lại, không lưu vào lịch sử.
      if (!input.value) { input.value = question; autosize(); }
      if (pending.length === 0) { pending = images; renderPreview(); }
      if (area.lastChild && area.lastChild.previousSibling) area.lastChild.previousSibling.remove(); // bỏ bong bóng câu hỏi vừa hiện
      return;
    }

    // Mỗi cuộc trò chuyện một môn: câu trả lời thuộc môn khác → chuyển cặp hỏi–đáp này sang cuộc trò chuyện mới của môn đó.
    const monAi = res.data.laTraLoiDuPhong ? '' : (res.data.monHoc || '');
    const userMsg = { role: 'user', text: question, thumbs: images.map(function (p) { return p.thumb; }), imageCount: images.length, fallback: !!res.data.laTraLoiDuPhong };
    const aiMsg = { role: 'model', text: res.data.traLoi, fallback: !!res.data.laTraLoiDuPhong, subject: monAi };
    let dest = target;
    let moved = false;
    if (target && monAi && hasOption(monAi)) {
      if (!target.subject) {
        target.subject = monAi;                          // câu đầu tiên quyết định môn của cuộc trò chuyện
      } else if (monAi !== target.subject) {
        const tuMon = target.subject;
        const dangXem = state.currentId;
        dest = createConversation('', monAi);            // createConversation tự mở cuộc mới…
        state.currentId = dangXem === convId ? dest.id : dangXem; // …chỉ giữ nếu học sinh vẫn đang xem cuộc vừa hỏi
        dest.messages.push({ role: 'notice', text: 'Câu hỏi này thuộc môn ' + monAi + ' nên được tách khỏi cuộc trò chuyện ' + tuMon + ' sang cuộc mới.' });
        target.messages.push({ role: 'notice', text: 'Một câu hỏi môn ' + monAi + ' đã được chuyển sang cuộc trò chuyện riêng.' });
        target.updatedAt = Date.now();
        moved = true;
      }
    }

    if (dest) {
      // Câu trả lời dự phòng: vẫn hiện trong khung chat nhưng cả cặp hỏi–đáp không đưa vào ngữ cảnh gửi AI.
      dest.messages.push(userMsg, aiMsg);
      if (dest.title === 'Cuộc trò chuyện mới') dest.title = (question || 'Ảnh đề bài').slice(0, 60);
      if (dest.messages.length > MAX_MESSAGES) dest.messages = dest.messages.slice(-MAX_MESSAGES);
      dest.updatedAt = Date.now() + 1;
      save();
      renderList();
    }
    if (moved && state.currentId === dest.id) {
      syncSubject();
      renderChat();
    } else if (state.currentId === convId) {
      appendAi(res.data.traLoi, res.data.laTraLoiDuPhong, !res.data.laTraLoiDuPhong, monAi);
      syncSubject();
    }
    updateQuota(res.data.quota);
  }

  // ---------- Khởi động ----------
  document.addEventListener('DOMContentLoaded', function () {
    app = document.getElementById('tv2AiApp');
    area = document.getElementById('chatArea');
    input = document.getElementById('aiInput');
    sendBtn = document.getElementById('aiSendBtn');
    attachBtn = document.getElementById('aiAttach');
    fileInput = document.getElementById('aiFile');
    subjectSel = document.getElementById('aiSubject');
    preview = document.getElementById('aiPreview');
    convList = document.getElementById('aiConvList');
    if (!app || !area || !input || !sendBtn) return;

    storageKey = 'donet.aiTutor.v1:' + (app.dataset.storageOwner || 'hocsinh').toLowerCase();
    load();
    if (!current() && state.convs.length) state.currentId = state.convs[0].id;

    // Mở từ nút "Hỏi AI về bài này": dùng lại cuộc trò chuyện của bài đó, chưa có thì tạo mới.
    const lessonId = parseInt(app.dataset.lessonId || '', 10);
    if (lessonId > 0) {
      let lc = state.convs.find(function (c) { return c.lessonId === lessonId; });
      if (!lc) {
        const mon = app.dataset.lessonSubject || '';
        lc = createConversation(mon, mon);
        lc.lessonId = lessonId;
        lc.lessonTitle = app.dataset.lessonTitle || 'bài học';
        lc.title = 'Bài: ' + lc.lessonTitle.slice(0, 54);
      }
      state.currentId = lc.id;
      save();
      if (window.history && history.replaceState) history.replaceState(null, '', location.pathname); // tải lại trang không tạo thêm cuộc mới
    }
    quotaExhausted = !!sendBtn.disabled;

    syncSubject();
    renderList();
    renderChat();

    sendBtn.addEventListener('click', send);
    input.addEventListener('input', autosize);
    input.addEventListener('keydown', function (e) {
      if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) { e.preventDefault(); send(); }
    });

    attachBtn.addEventListener('click', function () { fileInput.click(); });
    fileInput.addEventListener('change', function () { addFiles([...fileInput.files]); fileInput.value = ''; });
    input.addEventListener('paste', function (e) {
      const files = [...(e.clipboardData ? e.clipboardData.files : [])].filter(function (f) { return f.type.startsWith('image/'); });
      if (files.length && !quotaExhausted) { e.preventDefault(); addFiles(files); }
    });
    const box = document.getElementById('aiInputBox');
    ['dragenter', 'dragover'].forEach(function (ev) {
      box.addEventListener(ev, function (e) { e.preventDefault(); if (!quotaExhausted) box.classList.add('dragover'); });
    });
    ['dragleave', 'drop'].forEach(function (ev) {
      box.addEventListener(ev, function (e) { e.preventDefault(); box.classList.remove('dragover'); });
    });
    box.addEventListener('drop', function (e) {
      if (quotaExhausted || !e.dataTransfer) return;
      addFiles([...e.dataTransfer.files].filter(function (f) { return f.type.startsWith('image/'); }));
    });

    subjectSel.addEventListener('change', function () {
      const conv = current();
      if (conv && conv.messages.length > 0) {
        // Đổi môn ưu tiên giữa chừng → mở cuộc trò chuyện mới (mỗi cuộc trò chuyện một môn).
        const next = createConversation(subjectSel.value);
        next.messages.push({ role: 'notice', text: subjectSel.value
          ? 'Cuộc trò chuyện mới, ưu tiên môn ' + subjectSel.value + '.'
          : 'Cuộc trò chuyện mới, AI tự nhận môn.' });
        save();
      } else if (conv) {
        conv.preferred = subjectSel.value;
        conv.subject = subjectSel.value;
        save();
      }
      syncSubject(); renderList(); renderChat();
    });

    document.getElementById('aiNewChat').addEventListener('click', function () {
      if (sending) return;
      const conv = current();
      if (conv && conv.messages.length === 0) { input.focus(); return; } // đang ở cuộc trống rồi
      createConversation(subjectSel.value);
      syncSubject(); renderList(); renderChat();
      input.focus();
    });
  });
})();
