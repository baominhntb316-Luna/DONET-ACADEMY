// ========================================================
// DONET ACADEMY — TV2 COURSES MODULE (evolve_01)
// • Chống bấm đúp nút Mua/Ghi danh khóa học (Backend vẫn chặn trùng bằng unique index).
// • Đánh dấu hoàn thành bài học qua AJAX (Frontend BFF), cập nhật thanh tiến độ không tải lại trang.
// • Đo thời gian học trên trang để lưu ThoiGianHocGiay.
// • Đếm ngược thời gian học tối thiểu (Backend tính từ lúc mở bài) rồi mới mở nút "Đánh dấu hoàn thành".
// ========================================================
(function () {
  const startedAt = Date.now();

  function initPurchaseGuard() {
    document.querySelectorAll('form[data-tv2-purchase]').forEach(function (form) {
      form.addEventListener('submit', function (e) {
        // Khóa có phí: hỏi lại trước khi trừ tiền ví (tránh bấm nhầm).
        const msg = form.getAttribute('data-confirm');
        if (msg && !window.confirm(msg)) { e.preventDefault(); return; }
        const btn = form.querySelector('button[type="submit"]');
        if (btn) {
          if (!btn.dataset.label) btn.dataset.label = btn.textContent;
          btn.disabled = true;
          btn.textContent = 'Đang xử lý...';
        }
      });
    });
  }

  // Bấm Back sau khi mua: trình duyệt khôi phục trang từ bộ nhớ đệm (bfcache) với nút đang khóa "Đang xử lý..." → mở lại nút.
  window.addEventListener('pageshow', function (e) {
    if (!e.persisted) return;
    document.querySelectorAll('form[data-tv2-purchase] button[type="submit"]').forEach(function (btn) {
      btn.disabled = false;
      if (btn.dataset.label) btn.textContent = btn.dataset.label;
    });
  });

  function initCompleteButton() {
    const btn = document.getElementById('tv2CompleteBtn');
    if (!btn || !window.DonetApi) return;

    // Đếm ngược: hết giờ mới bật nút (Backend vẫn kiểm tra lại, đây chỉ là hiển thị).
    let wait = parseInt(btn.getAttribute('data-wait-seconds') || '0', 10);
    if (wait > 0) {
      const timer = setInterval(function () {
        wait -= 1;
        if (wait <= 0) {
          clearInterval(timer);
          btn.disabled = false;
          btn.removeAttribute('title');
          btn.textContent = 'Đánh dấu hoàn thành';
          return;
        }
        btn.textContent = 'Hoàn thành sau ' + Math.floor(wait / 60) + ':' + String(wait % 60).padStart(2, '0');
      }, 1000);
    }

    btn.addEventListener('click', async function () {
      const lessonId = btn.getAttribute('data-lesson-id');
      if (!lessonId || btn.disabled) return;

      btn.disabled = true;
      const seconds = Math.min(86400, Math.round((Date.now() - startedAt) / 1000));
      const token = window.DonetApi.getAntiForgeryToken(document.getElementById('tv2AntiforgeryForm') || document);
      const res = await window.DonetApi.post('/Student/Courses/Complete/' + lessonId, { thoiGianHocGiay: seconds }, { token: token });
      if (!res.ok || !res.data) {
        btn.disabled = false;
        return;
      }

      btn.textContent = 'Đã hoàn thành ✓';
      const pct = res.data.phanTramHoanThanh;
      const bar = document.getElementById('tv2ProgressBar');
      const text = document.getElementById('tv2ProgressText');
      if (bar) bar.style.width = pct + '%';
      if (text) text.textContent = pct + '%';
      const mark = document.querySelector('[data-outline-lesson="' + lessonId + '"] .tv2-done-mark');
      if (mark) mark.classList.remove('d-none');

      if (typeof window.showToast === 'function') {
        window.showToast('Đã hoàn thành bài học! Tiến độ khóa học: ' + pct + '%', 'success');
      }
    });
  }

  function initFavoriteButton() {
    const form = document.getElementById('tv2FavoriteForm');
    const btn = document.getElementById('tv2FavoriteBtn');
    if (!form || !btn || !window.DonetApi) return;

    form.addEventListener('submit', async function (e) {
      e.preventDefault();
      if (btn.disabled) return;
      const courseId = btn.getAttribute('data-course-id');
      if (!courseId) return;

      btn.disabled = true;
      const token = window.DonetApi.getAntiForgeryToken(form);
      const res = await window.DonetApi.post('/Student/Courses/ToggleFavorite/' + courseId, {}, { token: token });
      btn.disabled = false;
      if (!res.ok || !res.data) return;

      const isFav = !!res.data.daYeuThich;
      btn.setAttribute('data-favorited', isFav ? 'true' : 'false');
      btn.textContent = isFav ? 'Đã lưu yêu thích ✓' : 'Lưu vào yêu thích';
      btn.classList.toggle('btn-donet', isFav);
      btn.classList.toggle('btn-outline-donet', !isFav);

      if (typeof window.showToast === 'function') {
        window.showToast(isFav ? 'Đã lưu khóa học vào danh sách yêu thích.' : 'Đã bỏ khóa học khỏi danh sách yêu thích.', 'success');
      }
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    initPurchaseGuard();
    initCompleteButton();
    initFavoriteButton();
  });
})();
