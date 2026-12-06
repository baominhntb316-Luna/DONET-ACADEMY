// ========================================================
// DONET ACADEMY — TV2 AI TUTOR MODULE (evolve_01)
// Gửi câu hỏi qua Frontend BFF (/Student/AiTutor/Ask), hiển thị câu trả lời & cập nhật quota.
// Câu trả lời được chèn bằng textContent (không dùng innerHTML) để tránh XSS từ nội dung AI.
// ========================================================
(function () {
  const mascot = '/images/mascot_oriole.png';
  let sending = false;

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
      line = line.replace(/^\s{0,3}#{1,6}\s+/, '').replace(/^(\s*)[*-]\s+/, '$1• ');
      line.split(/(\*\*[^*]+\*\*)/g).forEach(function (part) {
        if (/^\*\*[^*]+\*\*$/.test(part)) {
          const b = document.createElement('strong');
          b.textContent = part.slice(2, -2);
          el.appendChild(b);
        } else if (part) {
          el.appendChild(document.createTextNode(part));
        }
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
    const res = await window.DonetApi.post('/Student/AiTutor/Ask',
      { cauHoi: question, monHoc: subject && subject.value ? subject.value : null },
      { token: token, toastOnError: false });

    typing.remove();
    sending = false;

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
    updateQuota(res.data.quota);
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
    document.querySelectorAll('[data-ai-suggest]').forEach(function (b) {
      b.addEventListener('click', function () {
        if (input) {
          input.value = b.getAttribute('data-ai-suggest') || '';
          input.focus();
        }
      });
    });
  });
})();
