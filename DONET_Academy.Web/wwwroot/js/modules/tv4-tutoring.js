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
      const policyRate = btn.getAttribute('data-policy-rate') || '100';

      const idInput = modal.querySelector('input[name="maDatLich"]');
      const summary = modal.querySelector('[data-cancel-summary]');
      const policyHint = modal.querySelector('[data-cancel-policy-hint]');
      if (idInput) idInput.value = bookingId;
      if (summary) summary.textContent = 'Buổi học #' + bookingId + ' — ' + subject + ' (' + startText + ')';
      if (policyHint) {
        if (hoursLeft >= policyHours) {
          policyHint.className = 'alert alert-success border-0 rounded-4 small mb-3';
          policyHint.textContent = 'Yêu cầu của bạn còn hơn ' + policyHours + ' giờ trước buổi học: đủ điều kiện hoàn ' + policyRate + '% học phí về ví sau khi Admin duyệt.';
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

  function initTeacherCancelModal() {
    const modal = document.getElementById('cancelTeacherModal');
    if (!modal) return;
    modal.addEventListener('show.bs.modal', function (event) {
      const btn = event.relatedTarget;
      if (!btn) return;
      const bookingId = btn.getAttribute('data-booking-id') || '';
      const subject = btn.getAttribute('data-subject') || '';
      const student = btn.getAttribute('data-student') || '';
      const idInput = modal.querySelector('input[name="maDatLich"]');
      const summary = modal.querySelector('[data-teacher-cancel-summary]');
      if (idInput) idInput.value = bookingId;
      if (summary) summary.textContent = 'Lịch #' + bookingId + ' — ' + subject + ' · Học sinh: ' + student;
    });
  }

  function initActiveClassroomLeaveGuard() {
    const activeContainer = document.querySelector('[data-classroom-active="true"]');
    if (!activeContainer) return;

    const sessionId = activeContainer.getAttribute('data-session-id') || '';
    const leaveBeaconUrl = activeContainer.getAttribute('data-leave-beacon-url') || '';
    if (!leaveBeaconUrl) return;

    let bypassLeaveGuard = false;
    let leaveRequestInFlight = false;

    function getToken() {
      const preferred = document.querySelector(
        '#studentLeaveForm input[name="__RequestVerificationToken"], #teacherLeaveForm input[name="__RequestVerificationToken"], #classroomAutoLeaveForm input[name="__RequestVerificationToken"], form[data-bypass-leave-guard="true"] input[name="__RequestVerificationToken"], input[name="__RequestVerificationToken"]'
      );
      return preferred ? preferred.value : '';
    }

    function buildBeaconFormData() {
      const fd = new FormData();
      const token = getToken();
      if (token) fd.append('__RequestVerificationToken', token);
      if (sessionId) fd.append('id', sessionId);
      return fd;
    }

    function sendLeaveFetch() {
      return Promise.race([
        fetch(leaveBeaconUrl, {
          method: 'POST',
          body: buildBeaconFormData(),
          keepalive: true,
          credentials: 'same-origin'
        }).catch(function () { /* noop */ }),
        new Promise(function (resolve) {
          setTimeout(resolve, 500);
        })
      ]);
    }

    document.querySelectorAll('form[data-bypass-leave-guard="true"]').forEach(function (form) {
      form.addEventListener('submit', function () {
        bypassLeaveGuard = true;
      });
    });

    document.addEventListener('click', function (e) {
      if (bypassLeaveGuard || e.defaultPrevented) return;
      if (e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;

      const anchor = e.target && e.target.closest ? e.target.closest('a') : null;
      if (!anchor) return;

      const rawHref = (anchor.getAttribute('href') || '').trim();
      if (!rawHref || rawHref.startsWith('#') || rawHref.toLowerCase().startsWith('javascript:')) return;
      if ((anchor.getAttribute('target') || '').toLowerCase() === '_blank') return;
      if (anchor.hasAttribute('data-bs-toggle')) return;

      let targetUrl;
      try {
        targetUrl = new URL(anchor.href, window.location.origin);
      } catch (_) {
        return;
      }

      if (
        targetUrl.origin === window.location.origin &&
        targetUrl.pathname === window.location.pathname &&
        targetUrl.search === window.location.search
      ) {
        return;
      }

      e.preventDefault();
      if (leaveRequestInFlight) return;
      leaveRequestInFlight = true;
      bypassLeaveGuard = true;

      sendLeaveFetch().finally(function () {
        window.location.href = anchor.href;
      });
    });

    document.addEventListener('submit', function (e) {
      const form = e.target;
      if (!form || form.tagName !== 'FORM') return;
      if (form.hasAttribute('data-bypass-leave-guard')) {
        bypassLeaveGuard = true;
        return;
      }
      if (bypassLeaveGuard) return;
      if ((form.getAttribute('target') || '').toLowerCase() === '_blank') return;

      e.preventDefault();
      if (leaveRequestInFlight) return;
      leaveRequestInFlight = true;
      bypassLeaveGuard = true;

      sendLeaveFetch().finally(function () {
        HTMLFormElement.prototype.submit.call(form);
      });
    });

    window.addEventListener('pagehide', function () {
      if (bypassLeaveGuard) return;
      bypassLeaveGuard = true;
      if (navigator.sendBeacon) {
        navigator.sendBeacon(leaveBeaconUrl, buildBeaconFormData());
      }
    });
  }

  function initScheduleSlotTimeSync() {
    function pad2(num) {
      return String(num).padStart(2, '0');
    }

    function parseLocalDateTime(value) {
      if (!value) return null;
      const match = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})(?::(\d{2}))?/.exec(value.trim());
      if (!match) return null;

      const year = parseInt(match[1], 10);
      const month = parseInt(match[2], 10);
      const day = parseInt(match[3], 10);
      const hour = parseInt(match[4], 10);
      const minute = parseInt(match[5], 10);
      const dt = new Date(year, month - 1, day, hour, minute, 0, 0);
      return Number.isNaN(dt.getTime()) ? null : dt;
    }

    function formatIsoLocal(dt) {
      return (
        String(dt.getFullYear()).padStart(4, '0') + '-' +
        pad2(dt.getMonth() + 1) + '-' +
        pad2(dt.getDate()) + 'T' +
        pad2(dt.getHours()) + ':' +
        pad2(dt.getMinutes())
      );
    }

    function formatVn24h(dt) {
      return (
        pad2(dt.getDate()) + '/' +
        pad2(dt.getMonth() + 1) + '/' +
        String(dt.getFullYear()).padStart(4, '0') + ' ' +
        pad2(dt.getHours()) + ':' +
        pad2(dt.getMinutes())
      );
    }

    ['addSlotModal', 'editSlotModal'].forEach(function (modalId) {
      const modal = document.getElementById(modalId);
      if (!modal) return;
      const startInput = modal.querySelector('input[name="thoiGianBatDau"]');
      const endInput = modal.querySelector('input[name="thoiGianKetThuc"]');
      const previewEl = modal.querySelector('[data-slot-sync-preview]');
      if (!startInput || !endInput) return;

      function updatePreview() {
        if (!previewEl) return;
        const startDt = parseLocalDateTime(startInput.value);
        const endDt = parseLocalDateTime(endInput.value);
        if (startDt && endDt) {
          previewEl.textContent =
            'Khung giờ (24h VN): ' + formatVn24h(startDt) + ' → ' + formatVn24h(endDt);
        } else {
          previewEl.textContent = '';
        }
      }

      function syncEndTime() {
        const startDt = parseLocalDateTime(startInput.value);
        if (!startDt) return;
        const endDt = new Date(
          startDt.getFullYear(),
          startDt.getMonth(),
          startDt.getDate(),
          startDt.getHours(),
          startDt.getMinutes() + 90,
          0,
          0
        );
        endInput.value = formatIsoLocal(endDt);
        updatePreview();
      }

      ['input', 'change', 'keyup', 'blur'].forEach(function (evt) {
        startInput.addEventListener(evt, syncEndTime);
      });
      ['input', 'change'].forEach(function (evt) {
        endInput.addEventListener(evt, updatePreview);
      });

      if (modalId === 'addSlotModal') {
        modal.addEventListener('show.bs.modal', syncEndTime);
      } else {
        modal.addEventListener('show.bs.modal', function () {
          window.setTimeout(updatePreview, 0);
        });
      }
      updatePreview();
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    initDoubleSubmitGuards();
    initCancelModal();
    initReviewModal();
    initEditSlotModal();
    initCompleteSessionModal();
    initTeacherCancelModal();
    initActiveClassroomLeaveGuard();
    initScheduleSlotTimeSync();
  });
})();
