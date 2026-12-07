// ========================================================
// DONET ACADEMY — TV4 COMMUNITY INTERACTION MODULE (evolve_01)
// Xử lý Vote AJAX 1 phiếu/người (qua Frontend BFF), modal Báo cáo vi phạm & Sửa bài.
// ========================================================
(function () {
  const prefersReducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  function pulseScore(el) {
    if (!el || prefersReducedMotion) return;
    el.style.transition = 'transform 160ms cubic-bezier(0.16, 1, 0.3, 1)';
    el.style.transform = 'scale(1.16)';
    window.setTimeout(function () {
      el.style.transform = 'scale(1)';
    }, 160);
  }

  function initVoteButtons() {
    document.querySelectorAll('[data-vote-post-id]').forEach(function (btn) {
      btn.addEventListener('click', async function () {
        if (!window.DonetApi) return;
        const postId = btn.getAttribute('data-vote-post-id');
        const value = parseInt(btn.getAttribute('data-vote-value') || '1', 10);
        const box = btn.closest('[data-vote-box]');
        if (!postId || !box) return;
        if (box.dataset.voting === 'true') return;

        const boxButtons = box.querySelectorAll('button');
        box.dataset.voting = 'true';
        boxButtons.forEach(function (b) { b.disabled = true; });

        try {
          const res = await window.DonetApi.post('/Student/Community/Vote/' + postId, { diemVote: value }, { toastOnError: false });
          if (res.status === 401) {
            const expiredMsg = res.message || res.error || 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.';
            if (typeof window.showToast === 'function') {
              window.showToast(expiredMsg, 'error');
            } else {
              window.alert(expiredMsg);
            }
            return;
          }
          if (!res.ok || !res.data) {
            const errMsg = res.error || res.message || 'Không thể ghi nhận bình chọn. Vui lòng thử lại.';
            if (typeof window.showToast === 'function') {
              window.showToast(errMsg, 'error');
            }
            return;
          }

          const scoreEl = box.querySelector('[data-vote-score]');
          if (scoreEl) {
            scoreEl.textContent = String(res.data.diemVote);
            pulseScore(scoreEl);
          }

          const upBtn = box.querySelector('[data-vote-value="1"]');
          const downBtn = box.querySelector('[data-vote-value="-1"]');
          const uv = res.data.userVote;
          if (upBtn) {
            upBtn.classList.toggle('btn-warning', uv === 1);
            upBtn.classList.toggle('text-dark', uv === 1);
            upBtn.classList.toggle('btn-outline-secondary', uv !== 1);
          }
          if (downBtn) {
            downBtn.classList.toggle('btn-danger', uv === -1);
            downBtn.classList.toggle('text-white', uv === -1);
            downBtn.classList.toggle('btn-outline-secondary', uv !== -1);
          }
        } finally {
          delete box.dataset.voting;
          boxButtons.forEach(function (b) { b.disabled = false; });
        }
      });
    });
  }

  function initReportModal() {
    const modal = document.getElementById('reportViolationModal');
    if (!modal) return;
    modal.addEventListener('show.bs.modal', function (event) {
      const btn = event.relatedTarget;
      if (!btn) return;
      const typeInput = modal.querySelector('input[name="loaiDoiTuong"]');
      const idInput = modal.querySelector('input[name="maDoiTuong"]');
      const reasonInput = modal.querySelector('textarea[name="lyDo"]');
      const label = modal.querySelector('[data-report-target-label]');
      if (typeInput) typeInput.value = btn.getAttribute('data-target-type') || 'BaiDang';
      if (idInput) idInput.value = btn.getAttribute('data-target-id') || '';
      if (reasonInput) reasonInput.value = '';
      if (label) label.textContent = btn.getAttribute('data-target-label') || 'Nội dung cộng đồng';
    });
  }

  function initSubmitOnce() {
    function resetSubmittedForms() {
      document.querySelectorAll('form[data-donet-submit-once="true"]').forEach(function (form) {
        delete form.dataset.donetSubmitting;
        form.querySelectorAll('button[type="submit"], input[type="submit"]').forEach(function (btn) {
          btn.disabled = false;
          if (btn.dataset.originalText !== undefined) {
            btn.textContent = btn.dataset.originalText;
          }
        });
      });
    }

    document.querySelectorAll('form[data-donet-submit-once="true"]').forEach(function (form) {
      form.addEventListener('submit', function (e) {
        if (e.defaultPrevented) return;
        if (form.dataset.donetSubmitting === 'true') {
          e.preventDefault();
          return;
        }
        form.dataset.donetSubmitting = 'true';
        const btn = form.querySelector('button[type="submit"]');
        if (btn && !btn.disabled) {
          btn.disabled = true;
          btn.dataset.originalText = btn.textContent || '';
          btn.textContent = btn.getAttribute('data-loading-text') || 'Đang xử lý...';
        }
      });
    });

    window.addEventListener('pageshow', function () {
      resetSubmittedForms();
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    initVoteButtons();
    initReportModal();
    initSubmitOnce();
  });
})();
