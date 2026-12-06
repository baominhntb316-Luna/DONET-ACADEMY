// ========================================================
// DONET ACADEMY — TV2 AI TUTOR MODULE (evolve_01)
// Gửi câu hỏi qua Frontend BFF (/Student/AiTutor/Ask), hiển thị câu trả lời & cập nhật quota.
// Câu trả lời được chèn bằng textContent (không dùng innerHTML) để tránh XSS từ nội dung AI.
// Nhớ ngữ cảnh: gửi kèm tối đa 6 lượt hỏi–đáp gần nhất; đổi môn hoặc bấm "Cuộc trò chuyện mới" thì bắt đầu lại.
// ========================================================
(function () {
  const mascot = '/images/mascot_oriole.png';
  const MAX_TURNS = 6;               // khớp Tv2Rules.SoLuotNhoAiToiDa
  let sending = false;
  let history = [];                  // [{ vaiTro: 'user'|'model', noiDung }]
  let conversationId = 0;            // đổi khi bắt đầu cuộc trò chuyện mới → bỏ qua câu trả lời đến muộn

  // Gợi ý nhanh theo môn (khóa = tên môn trong danh sách chọn môn).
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

  function scrollToBottom(area) {
    area.scrollTop = area.scrollHeight;
  }

  function appendStudent(area, text) {
    const row = document.createElement('div');
    row.className = 'd-flex gap-3 align-items-start align-self-end flex-row-reverse tv2-chat-row';
    const bubble = document.createElement('div');
    bubble.className = 'p-3 text-white rounded-4 shadow-sm small';
    bubble.style.background = 'var(--gradient-primary)';
    bubble.style.whiteSpace = 'pre-line';
    bubble.textContent = text;
    row.appendChild(bubble);
    area.appendChild(row);
    scrollToBottom(area);
  }

  // Gemini hay trả Markdown (#, **, ---). Hiển thị gọn mà vẫn an toàn: chỉ tạo text node và <strong>,
  // không bao giờ dùng innerHTML với nội dung AI.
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
        part.split(/((?:^|(?<=[\s(“"'.,:;]))[*_](?=\S)[^*_\n]*?\S[*_](?=$|[\s).,:;!?”"']))/g).forEach(function (seg) {
          if (!seg) return;
          if (/^[*_]\S[\s\S]*\S[*_]$|^[*_]\S[*_]$/.test(seg) && seg[0] === seg[seg.length - 1]) {
            const i = document.createElement('em');
            i.textContent = seg.slice(1, -1);
            el.appendChild(i);
          } else {
            el.appendChild(document.createTextNode(seg));
          }
        });
      });
    });
  }

  function appendAi(area, text, isFallback) {
    const row = document.createElement('div');
    row.className = 'd-flex gap-3 align-items-start tv2-chat-row';

    const img = document.createElement('img');
    img.src = mascot;
    img.alt = 'AI Mascot';
    img.width = 40;
    img.height = 40;
    img.className = 'rounded-circle border bg-white p-1';

    const bubble = document.createElement('div');
    bubble.className = 'p-3 bg-white border rounded-4 shadow-sm';
    const name = document.createElement('div');
    name.className = 'fw-bold small mb-1 ' + (isFallback ? 'text-muted' : 'text-warning');
    name.textContent = isFallback ? 'Bé Chim Hoàng Anh AI (tạm thời bận)' : 'Bé Chim Hoàng Anh AI';
    const body = document.createElement('div');
    body.className = 'small text-dark';
    body.style.whiteSpace = 'pre-line';
    renderAiText(body, text);

    bubble.appendChild(name);
    bubble.appendChild(body);
    row.appendChild(img);
    row.appendChild(bubble);
    area.appendChild(row);
    scrollToBottom(area);
    return row;
  }

  let quotaExhausted = false;

  function updateQuota(quota) {
    if (!quota) return;
    const used = document.getElementById('tv2QuotaUsed');
    const limit = document.getElementById('tv2QuotaLimit');
    const out = document.getElementById('tv2QuotaOut');
    const btn = document.getElementById('aiSendBtn');
    const input = document.getElementById('aiInput');
    if (used) used.textContent = quota.soLuotDaDung;
    if (limit) limit.textContent = quota.soLuotToiDaNgay;
    quotaExhausted = quota.soLuotConLai <= 0;
    if (out) out.classList.toggle('d-none', !quotaExhausted);
    if (btn) btn.disabled = quotaExhausted;
    if (input) input.disabled = quotaExhausted;
  }

  async function send() {
    const input = document.getElementById('aiInput');
    const subject = document.getElementById('aiSubject');
    const area = document.getElementById('chatArea');
    const btn = document.getElementById('aiSendBtn');
    if (!input || !area || !btn || sending || btn.disabled || quotaExhausted || !window.DonetApi) return;

    const question = input.value.trim();
    if (question.length < 2) {
      if (typeof window.showToast === 'function') window.showToast('Câu hỏi quá ngắn.', 'error');
      return;
    }

    sending = true;
    btn.disabled = true;
    appendStudent(area, question);
    input.value = '';
    const typing = appendAi(area, 'Đang suy nghĩ...', true);

    const token = window.DonetApi.getAntiForgeryToken(document.getElementById('tv2AiAntiforgeryForm') || document);
    const myConversation = conversationId;
    const res = await window.DonetApi.post('/Student/AiTutor/Ask',
      { cauHoi: question, monHoc: subject && subject.value ? subject.value : null, lichSu: history.slice(-MAX_TURNS * 2) },
      { token: token, toastOnError: false });

    typing.remove();
    sending = false;
    if (myConversation !== conversationId) { btn.disabled = quotaExhausted; return; } // đã đổi môn/bắt đầu lại trong lúc chờ

    if (!res.ok || !res.data) {
      appendAi(area, res.error || 'Không thể gửi câu hỏi. Vui lòng thử lại.', true);
      if (res.status === 429) {
        quotaExhausted = true;
        const out = document.getElementById('tv2QuotaOut');
        if (out) out.classList.remove('d-none');
        btn.disabled = true;
        input.disabled = true;
      } else {
        btn.disabled = quotaExhausted;
      }
      return;
    }

    btn.disabled = false;
    appendAi(area, res.data.traLoi, res.data.laTraLoiDuPhong);
    if (!res.data.laTraLoiDuPhong) {
      history.push({ vaiTro: 'user', noiDung: question }, { vaiTro: 'model', noiDung: res.data.traLoi });
      if (history.length > MAX_TURNS * 2) history = history.slice(-MAX_TURNS * 2);
    }
    updateQuota(res.data.quota);
  }

  function appendNotice(area, text) {
    const row = document.createElement('div');
    row.className = 'text-center small text-muted tv2-chat-notice';
    const pill = document.createElement('span');
    pill.className = 'badge rounded-pill bg-light text-secondary border px-3 py-2 fw-normal';
    pill.textContent = text;
    row.appendChild(pill);
    area.appendChild(row);
    scrollToBottom(area);
  }

  function renderSuggestions(subjectName) {
    const box = document.getElementById('aiSuggestList');
    const input = document.getElementById('aiInput');
    if (!box) return;
    box.replaceChildren();
    (SUGGESTIONS[subjectName] || SUGGESTIONS['']).forEach(function (item) {
      const b = document.createElement('button');
      b.type = 'button';
      b.className = 'btn-outline-donet py-1 px-3 small';
      b.textContent = item[0];
      b.addEventListener('click', function () {
        if (input && !input.disabled) { input.value = item[1]; input.focus(); }
      });
      box.appendChild(b);
    });
  }

  function subjectLabel(subject) {
    return subject && subject.value ? subject.value : 'Mọi môn';
  }

  function startNewConversation(message) {
    conversationId++;
    history = [];
    const area = document.getElementById('chatArea');
    if (area && message) appendNotice(area, message);
  }

  document.addEventListener('DOMContentLoaded', function () {
    const btn = document.getElementById('aiSendBtn');
    const input = document.getElementById('aiInput');
    quotaExhausted = !!(btn && btn.disabled);
    if (quotaExhausted && input) input.disabled = true;
    if (btn) btn.addEventListener('click', send);
    if (input) {
      input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && !e.shiftKey) {
          e.preventDefault();
          if (!btn || btn.disabled || quotaExhausted) return;
          send();
        }
      });
    }
    const subject = document.getElementById('aiSubject');
    if (subject) {
      renderSuggestions(subject.value);
      if (input) input.placeholder = subject.value ? 'Hỏi về môn ' + subject.value + '...' : 'Nhập câu hỏi bài tập của bạn...';
      subject.addEventListener('change', function () {
        renderSuggestions(subject.value);
        if (input) input.placeholder = subject.value ? 'Hỏi về môn ' + subject.value + '...' : 'Nhập câu hỏi bài tập của bạn...';
        startNewConversation('Đã chuyển sang ' + (subject.value ? 'môn ' + subject.value : 'Mọi môn') +
          ' — bắt đầu cuộc trò chuyện mới, AI sẽ trả lời theo môn này.');
      });
    } else {
      renderSuggestions('');
    }
    const newChat = document.getElementById('aiNewChat');
    if (newChat) {
      newChat.addEventListener('click', function () {
        const area = document.getElementById('chatArea');
        if (area) area.querySelectorAll('.tv2-chat-row:not(:first-child), .tv2-chat-notice').forEach(function (n) { n.remove(); });
        startNewConversation('Cuộc trò chuyện mới (' + subjectLabel(subject) + ') — AI không còn nhớ các câu trước.');
      });
    }
  });
})();
