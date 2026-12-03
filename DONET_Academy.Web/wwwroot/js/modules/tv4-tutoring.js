// ========================================================
// DONET ACADEMY — TV4 TUTORING INTERACTION MODULE (evolve_01)
// Xử lý chống double-submit đặt lịch, modal hủy 48h, chọn sao đánh giá và sửa lịch rảnh.
// ========================================================
(function () {
  function initDoubleSubmitGuards() {
    document.querySelectorAll('form[data-donet-submit-once="true"]').forEach(function (form) {
      form.addEventListener('submit', function () {
        const btn = form.querySelector('button[type="submit"]');
        if (btn && !btn.disabled) {
          btn.disabled = true;
          btn.dataset.originalText = btn.textContent || '';
          btn.textContent = btn.dataset.loadingText || 'Đang xử lý...';
        }
      });
    });
  }

  function initCancelModal() {
    const modal = document.getElementById('cancelBookingModal');
    if (!modal) return;
    modal.addEventListener('show.bs.modal', function (event) {
      const btn = event.relatedTarget;
      if (!btn) return;
      const bookingId = btn.getAttribute('data-booking-id') || '';
      const subject = btn.getAttribute('data-subject') || '';
      const startText = btn.getAttribute('data-start') || '';
      const hoursLeft = parseFloat(btn.getAttribute('data-hours-left') || '0');
      const policyHours = parseInt(btn.getAttribute('data-policy-hours') || '48', 10);

      const idInput = modal.querySelector('input[name="maDatLich"]');
      const summary = modal.querySelector('[data-cancel-summary]');
      const policyHint = modal.querySelector('[data-cancel-policy-hint]');
      if (idInput) idInput.value = bookingId;
      if (summary) summary.textContent = 'Buổi học #' + bookingId + ' — ' + subject + ' (' + startText + ')';
      if (policyHint) {
        if (hoursLeft >= policyHours) {
          policyHint.className = 'alert alert-success border-0 rounded-4 small mb-3';
          policyHint.textContent = 'Yêu cầu của bạn còn hơn ' + policyHours + ' giờ trước buổi học: đủ điều kiện hoàn 100% học phí về ví sau khi Admin duyệt.';
        } else {
          policyHint.className = 'alert alert-warning border-0 rounded-4 small mb-3';
          policyHint.textContent = 'Lưu ý: Buổi học còn dưới ' + policyHours + ' giờ. Theo chính sách, hủy sát giờ sẽ hoàn 0đ (chờ Admin xác nhận).';
        }
      }
    });
  }

  function initReviewModal() {
    const modal = document.getElementById('reviewBookingModal');
    if (!modal) return;
    const starInput = modal.querySelector('input[name="soSao"]');
    const stars = modal.querySelectorAll('[data-star-value]');
    const label = modal.querySelector('[data-star-label]');
    const labels = {
      1: '1/5 — Cần cải thiện nhiều',
      2: '2/5 — Chưa đạt kỳ vọng',
      3: '3/5 — Bình thường',
      4: '4/5 — Tốt, dễ hiểu',
      5: '5/5 — Xuất sắc, rất tận tâm'
    };

    function paintStars(val) {
      if (starInput) starInput.value = String(val);
      stars.forEach(function (s) {
        const v = parseInt(s.getAttribute('data-star-value') || '0', 10);
        s.classList.toggle('btn-warning', v <= val);
        s.classList.toggle('text-dark', v <= val);
        s.classList.toggle('btn-outline-secondary', v > val);
      });
      if (label) label.textContent = labels[val] || '';
    }

    stars.forEach(function (s) {
      s.addEventListener('click', function () {
        paintStars(parseInt(s.getAttribute('data-star-value') || '5', 10));
      });
    });

    modal.addEventListener('show.bs.modal', function (event) {
      const btn = event.relatedTarget;
      if (!btn) return;
      const idInput = modal.querySelector('input[name="maDatLich"]');
      const titleEl = modal.querySelector('[data-review-title]');
      if (idInput) idInput.value = btn.getAttribute('data-booking-id') || '';
      if (titleEl) titleEl.textContent = (btn.getAttribute('data-teacher') || 'Giáo viên') + ' — ' + (btn.getAttribute('data-subject') || '');
      paintStars(5);
    });
  }

  function initEditSlotModal() {
    const modal = document.getElementById('editSlotModal');
    if (!modal) return;
    modal.addEventListener('show.bs.modal', function (event) {
      const btn = event.relatedTarget;
      if (!btn) return;
      const setVal = function (sel, val) {
        const el = modal.querySelector(sel);
        if (el) el.value = val || '';
      };
      setVal('input[name="id"]', btn.getAttribute('data-slot-id'));
      setVal('select[name="maMonHoc"]', btn.getAttribute('data-subject-id'));
      setVal('input[name="thoiGianBatDau"]', btn.getAttribute('data-start-iso'));
      setVal('input[name="thoiGianKetThuc"]', btn.getAttribute('data-end-iso'));
      setVal('input[name="giaTien"]', btn.getAttribute('data-price'));
      setVal('input[name="rowVersionBase64"]', btn.getAttribute('data-rowversion'));
    });
  }

  function initCompleteSessionModal() {
    const modal = document.getElementById('completeSessionModal');
    if (!modal) return;
    modal.addEventListener('show.bs.modal', function (event) {
      const btn = event.relatedTarget;
      if (!btn) return;
      const idInput = modal.querySelector('input[name="id"]');
      const summary = modal.querySelector('[data-complete-summary]');
      if (idInput) idInput.value = btn.getAttribute('data-session-id') || '';
      if (summary) summary.textContent = (btn.getAttribute('data-subject') || '') + ' — Học sinh: ' + (btn.getAttribute('data-student') || '');
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    initDoubleSubmitGuards();
    initCancelModal();
    initReviewModal();
    initEditSlotModal();
    initCompleteSessionModal();
  });
})();
