// ========================================================
// DONET ACADEMY — TV4 TUTORING INTERACTION MODULE (evolve_01)
// Xử lý chống double-submit đặt lịch, modal hủy 48h, chọn sao đánh giá và sửa lịch rảnh.
// ========================================================
(function () {
  function initDoubleSubmitGuards() {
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
          btn.textContent = btn.dataset.loadingText || 'Đang xử lý...';
        }
      });
    });

    window.addEventListener('pageshow', function () {
      resetSubmittedForms();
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
      const startUtc = btn.getAttribute('data-start-utc') || '';
      const startMs = startUtc ? Date.parse(startUtc) : NaN;
      const hoursLeft = !Number.isNaN(startMs)
        ? (startMs - Date.now()) / 3600000
        : parseFloat(btn.getAttribute('data-hours-left') || '0');
      const policyHours = parseInt(btn.getAttribute('data-policy-hours') || '48', 10);
      const policyRateRaw = parseFloat(btn.getAttribute('data-policy-rate') || '100');
      const policyRate = Number.isNaN(policyRateRaw) ? 100 : policyRateRaw;
      const policyRateLabel = Number.isInteger(policyRate)
        ? String(policyRate)
        : policyRate.toFixed(2).replace(/\.?0+$/, '');

      const idInput = modal.querySelector('input[name="maDatLich"]');
      const reasonInput = modal.querySelector('textarea[name="lyDoHuy"]');
      const summary = modal.querySelector('[data-cancel-summary]');
      const policyHint = modal.querySelector('[data-cancel-policy-hint]');
      if (idInput) idInput.value = bookingId;
      if (reasonInput) reasonInput.value = '';
      if (summary) summary.textContent = 'Buổi học #' + bookingId + ' — ' + subject + ' (' + startText + ')';
      if (policyHint) {
        if (hoursLeft >= policyHours && policyRate > 0) {
          policyHint.className = 'alert alert-success border-0 rounded-4 small mb-3';
          policyHint.textContent = 'Yêu cầu của bạn còn hơn ' + policyHours + ' giờ trước buổi học: đủ điều kiện hoàn ' + policyRateLabel + '% học phí về ví sau khi Admin duyệt.';
        } else if (hoursLeft >= policyHours && policyRate <= 0) {
          policyHint.className = 'alert alert-warning border-0 rounded-4 small mb-3';
          policyHint.textContent = 'Lưu ý: Chính sách hủy hiện tại áp dụng mức hoàn 0% (hoàn 0đ), yêu cầu sẽ chờ Admin xét duyệt.';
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
      const commentInput = modal.querySelector('textarea[name="binhLuan"]');
      const titleEl = modal.querySelector('[data-review-title]');
      if (idInput) idInput.value = btn.getAttribute('data-booking-id') || '';
      if (commentInput) commentInput.value = '';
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
      const noteInput = modal.querySelector('textarea[name="ghiChuBuoiHoc"]');
      const summary = modal.querySelector('[data-complete-summary]');
      if (idInput) idInput.value = btn.getAttribute('data-session-id') || '';
      if (noteInput) noteInput.value = '';
      if (summary) summary.textContent = (btn.getAttribute('data-subject') || '') + ' — Học sinh: ' + (btn.getAttribute('data-student') || '');
    });
  }

  function initTeacherCancelModal() {
    const modal = document.getElementById('cancelTeacherModal');
    if (modal) {
      modal.addEventListener('show.bs.modal', function (event) {
        const btn = event.relatedTarget;
        if (!btn) return;
        const bookingId = btn.getAttribute('data-booking-id') || '';
        const subject = btn.getAttribute('data-subject') || '';
        const student = btn.getAttribute('data-student') || '';
        const idInput = modal.querySelector('input[name="maDatLich"]');
        const reasonInput = modal.querySelector('textarea[name="lyDoHuy"]');
        const summary = modal.querySelector('[data-teacher-cancel-summary]');
        if (idInput) idInput.value = bookingId;
        if (reasonInput) reasonInput.value = '';
        if (summary) summary.textContent = 'Lịch #' + bookingId + ' — ' + subject + ' · Học sinh: ' + student;
      });
    }

    const roomModal = document.getElementById('cancelTeacherRoomModal');
    if (roomModal) {
      roomModal.addEventListener('show.bs.modal', function () {
        const reasonInput = roomModal.querySelector('textarea[name="lyDoHuy"]');
        if (reasonInput) reasonInput.value = '';
      });
    }
  }

  function initActiveClassroomLeaveGuard() {
    const activeContainer = document.querySelector('[data-classroom-active="true"]');
    if (!activeContainer) return;

    const sessionId = activeContainer.getAttribute('data-session-id') || '';
    const leaveBeaconUrl = activeContainer.getAttribute('data-leave-beacon-url') || '';
    const keepAliveUrl = activeContainer.getAttribute('data-keepalive-url') || '';
    if (!leaveBeaconUrl) return;

    window.__donetBypassLeaveGuard = false;
    let leaveRequestInFlight = false;

    function isBypassed() {
      return Boolean(window.__donetBypassLeaveGuard);
    }

    function setBypassed() {
      window.__donetBypassLeaveGuard = true;
    }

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

    function sendKeepAlive() {
      if (!keepAliveUrl || isBypassed()) return;
      fetch(keepAliveUrl, {
        method: 'POST',
        body: buildBeaconFormData(),
        keepalive: true,
        credentials: 'same-origin'
      }).catch(function () { /* noop */ });
    }

    sendKeepAlive();
    if (keepAliveUrl) {
      window.setTimeout(function () {
        if (!window.__donetBypassLeaveGuard) sendKeepAlive();
      }, 2500);
      window.setInterval(sendKeepAlive, 15000);
      window.addEventListener('online', sendKeepAlive);
      document.addEventListener('visibilitychange', function () {
        if (document.visibilityState === 'visible') sendKeepAlive();
      });
    }

    window.addEventListener('pageshow', function (event) {
      if (event.persisted) {
        window.__donetBypassLeaveGuard = false;
        leaveRequestInFlight = false;
        sendKeepAlive();
      }
    });

    function sendLeaveFetch(mode) {
      const sep = leaveBeaconUrl.indexOf('?') >= 0 ? '&' : '?';
      const targetUrl = leaveBeaconUrl + sep + 'mode=' + encodeURIComponent(mode || 'explicit');
      return Promise.race([
        fetch(targetUrl, {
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
        setBypassed();
      });
    });

    document.addEventListener('click', function (e) {
      if (isBypassed() || e.defaultPrevented) return;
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
        if (!targetUrl.hash) {
          setBypassed();
        }
        return;
      }

      e.preventDefault();
      if (leaveRequestInFlight) return;
      leaveRequestInFlight = true;
      setBypassed();

      sendLeaveFetch('explicit').finally(function () {
        window.location.href = anchor.href;
      });
    });

    document.addEventListener('submit', function (e) {
      if (e.defaultPrevented) return;
      const form = e.target;
      if (!form || form.tagName !== 'FORM') return;
      if (form.hasAttribute('data-bypass-leave-guard')) {
        setBypassed();
        return;
      }
      if (isBypassed()) return;
      if ((form.getAttribute('target') || '').toLowerCase() === '_blank') return;

      e.preventDefault();
      if (leaveRequestInFlight) return;
      leaveRequestInFlight = true;
      setBypassed();

      sendLeaveFetch('explicit').finally(function () {
        HTMLFormElement.prototype.submit.call(form);
      });
    });

    window.addEventListener('pagehide', function () {
      if (isBypassed()) return;
      setBypassed();
      const sep = leaveBeaconUrl.indexOf('?') >= 0 ? '&' : '?';
      const unloadUrl = leaveBeaconUrl + sep + 'mode=unload';
      if (navigator.sendBeacon) {
        navigator.sendBeacon(unloadUrl, buildBeaconFormData());
      }
    });
  }

  function initClassroomRealtimeSync() {
    const roomContainer = document.querySelector('[data-classroom-room="true"]');
    if (!roomContainer) return;

    const sessionId = roomContainer.getAttribute('data-session-id') || '';
    const role = roomContainer.getAttribute('data-room-role') || 'student';
    const statusUrl = roomContainer.getAttribute('data-status-url') || '';
    const initialSelfLeft = roomContainer.getAttribute('data-self-left') === 'true';
    const initialCompleted = roomContainer.getAttribute('data-is-completed') === 'true';
    const initialTerminal = roomContainer.dataset.isTerminal === 'true' || initialCompleted;
    const initialHasCancel = roomContainer.dataset.hasCancel === 'true';
    const initialCancelStatus = roomContainer.dataset.cancelStatus || '';
    const isBeforeOpen = roomContainer.getAttribute('data-before-open') === 'true';
    const openJoinIso = roomContainer.getAttribute('data-open-join-utc') || '';
    if (!sessionId || !statusUrl || initialTerminal) return;

    let reloading = false;
    let statusPollTimer = null;
    let partnerDeadlineMs = NaN;
    let partnerMsgPrefix = '';
    let partnerDetailEl = null;
    let partnerZeroSyncSent = false;
    let partnerCountdownTimer = null;

    function stopAllTimers() {
      if (statusPollTimer) {
        window.clearInterval(statusPollTimer);
        statusPollTimer = null;
      }
      stopPartnerCountdown();
    }

    function navigateSelfRefresh() {
      if (reloading) return;
      reloading = true;
      stopAllTimers();
      window.__donetBypassLeaveGuard = true;
      window.location.replace('/Classroom/Room/' + sessionId);
    }

    if (isBeforeOpen && openJoinIso) {
      const openMs = Date.parse(openJoinIso);
      const retryKey = 'donet:open-reload:' + sessionId;
      if (!Number.isNaN(openMs)) {
        let attempts = 0;
        try {
          attempts = parseInt(window.sessionStorage.getItem(retryKey) || '0', 10) || 0;
        } catch (_) { attempts = 0; }

        if (attempts < 2) {
          const minRetryAt = attempts > 0 ? Date.now() + 3000 : 0;
          const targetMs = Math.max(openMs + 2000, minRetryAt);
          const waitTimer = window.setInterval(function () {
            if (Date.now() >= targetMs) {
              window.clearInterval(waitTimer);
              try {
                window.sessionStorage.setItem(retryKey, String(attempts + 1));
              } catch (_) { /* noop */ }
              navigateSelfRefresh();
            }
          }, 1000);
        }
      }
    } else {
      try {
        window.sessionStorage.removeItem('donet:open-reload:' + sessionId);
      } catch (_) { /* noop */ }
    }

    function applyBadgeState(el, isLeft, isDisconnected, joinedText) {
      if (!el) return;
      if (isLeft) {
        el.className = 'badge bg-warning-subtle text-dark border border-warning';
        el.textContent = 'Tạm rời phòng';
      } else if (isDisconnected) {
        el.className = 'badge bg-warning-subtle text-dark border border-warning';
        el.textContent = 'Tạm mất kết nối';
      } else if (joinedText && joinedText !== 'Chưa điểm danh') {
        el.className = 'badge bg-success-subtle text-success border border-success-subtle';
        el.textContent = joinedText;
      } else {
        el.className = 'badge bg-light text-muted border';
        el.textContent = 'Chưa điểm danh';
      }
    }

    function applyAdminLeaveBadge(el, isLeft, isDisconnected) {
      if (!el) return;
      if (isLeft) {
        el.className = 'badge bg-warning-subtle text-dark border border-warning';
        el.textContent = 'Đang tạm rời phòng';
      } else if (isDisconnected) {
        el.className = 'badge bg-warning-subtle text-dark border border-warning';
        el.textContent = 'Tạm mất kết nối';
      } else {
        el.className = 'badge bg-light text-dark border';
        el.textContent = 'Bình thường';
      }
    }

    function stopPartnerCountdown() {
      if (partnerCountdownTimer) {
        window.clearInterval(partnerCountdownTimer);
        partnerCountdownTimer = null;
      }
    }

    function updatePartnerCountdownText() {
      if (!partnerDetailEl || Number.isNaN(partnerDeadlineMs)) return;
      const diffSec = Math.max(0, Math.floor((partnerDeadlineMs - Date.now()) / 1000));
      const mins = String(Math.floor(diffSec / 60)).padStart(2, '0');
      const secs = String(diffSec % 60).padStart(2, '0');
      partnerDetailEl.textContent = partnerMsgPrefix + ' Thời gian còn lại: ' + mins + ':' + secs;
      if (diffSec <= 0) {
        stopPartnerCountdown();
        if (!partnerZeroSyncSent) {
          partnerZeroSyncSent = true;
          window.setTimeout(syncStatus, 1000);
        }
      }
    }

    function startPartnerCountdown() {
      if (Number.isNaN(partnerDeadlineMs)) {
        stopPartnerCountdown();
        return;
      }
      updatePartnerCountdownText();
      if (!partnerCountdownTimer && !partnerZeroSyncSent) {
        partnerCountdownTimer = window.setInterval(updatePartnerCountdownText, 1000);
      }
    }

    function initPartnerBannerFromSsr() {
      if (role === 'admin') return;
      const banner = document.getElementById('partnerLiveStatusBanner');
      if (!banner) return;
      const ssrLeft = banner.getAttribute('data-partner-left') === 'true';
      const ssrLeaveIso = banner.getAttribute('data-partner-leave-utc') || '';
      if (!ssrLeft || !ssrLeaveIso) return;

      const parsedLeft = Date.parse(ssrLeaveIso);
      if (Number.isNaN(parsedLeft)) return;
      const limitSecs = 10 * 60;
      const accumulatedSecs = parseInt(banner.getAttribute('data-partner-accumulated-secs') || '0', 10) || 0;
      partnerDeadlineMs = parsedLeft + Math.max(0, limitSecs - accumulatedSecs) * 1000;
      partnerMsgPrefix = role === 'student'
        ? 'Nếu giáo viên không quay lại trong 10 phút, hệ thống sẽ tự đóng ca và hoàn tiền bảo vệ học sinh.'
        : 'Nếu quá 10 phút học sinh không quay lại, hệ thống sẽ tự động đóng ca và chuyển học phí cho bạn.';
      partnerDetailEl = banner.querySelector('.text-muted');
      startPartnerCountdown();
    }

    function renderPartnerBanner(data) {
      const banner = document.getElementById('partnerLiveStatusBanner');
      if (!banner) return;

      const partnerLeft = role === 'student' ? Boolean(data.giaoVienDaRoiPhong) : Boolean(data.hocSinhDaRoiPhong);
      const partnerDisconnected = role === 'student' ? Boolean(data.giaoVienTamMatKetNoi) : Boolean(data.hocSinhTamMatKetNoi);
      const leftAtRaw = role === 'student' ? data.thoiGianRoiPhongGiaoVien : data.thoiGianRoiPhongHocSinh;
      const accumulatedSecs = Number(role === 'student' ? data.thoiGianDaRoiGiaoVienGiay : data.thoiGianDaRoiHocSinhGiay) || 0;
      const limitSecs = 10 * 60;

      while (banner.firstChild) banner.removeChild(banner.firstChild);

      if (!partnerLeft && !partnerDisconnected) {
        banner.classList.add('d-none');
        stopPartnerCountdown();
        partnerDeadlineMs = NaN;
        partnerDetailEl = null;
        partnerZeroSyncSent = false;
        return;
      }

      banner.classList.remove('d-none');
      const title = document.createElement('div');
      title.className = 'fw-semibold text-dark';
      const detail = document.createElement('div');
      detail.className = 'text-muted';

      if (partnerLeft) {
        title.textContent = role === 'student'
          ? 'Giáo viên đang tạm rời phòng dạy.'
          : 'Học sinh đang tạm rời khỏi phòng.';

        const prevDeadlineMs = partnerDeadlineMs;
        const parsedLeft = leftAtRaw ? Date.parse(leftAtRaw) : NaN;
        partnerDeadlineMs = !Number.isNaN(parsedLeft)
          ? parsedLeft + Math.max(0, limitSecs - accumulatedSecs) * 1000
          : NaN;
        if (partnerDeadlineMs !== prevDeadlineMs) {
          partnerZeroSyncSent = false;
        }

        partnerMsgPrefix = role === 'student'
          ? 'Nếu giáo viên không quay lại trong 10 phút, hệ thống sẽ tự đóng ca và hoàn tiền bảo vệ học sinh.'
          : 'Nếu quá 10 phút học sinh không quay lại, hệ thống sẽ tự động đóng ca và chuyển học phí cho bạn.';
        partnerDetailEl = detail;

        if (!Number.isNaN(partnerDeadlineMs)) {
          startPartnerCountdown();
        } else {
          stopPartnerCountdown();
          detail.textContent = partnerMsgPrefix;
        }
      } else {
        stopPartnerCountdown();
        partnerDeadlineMs = NaN;
        partnerDetailEl = null;
        partnerZeroSyncSent = false;
        title.textContent = role === 'student'
          ? 'Giáo viên đang tạm mất kết nối.'
          : 'Học sinh đang tạm mất kết nối.';
        detail.textContent = role === 'student'
          ? 'Hệ thống đang chờ giáo viên mở lại phòng dạy (tối đa 1 phút xác nhận trước khi tính tạm rời phòng).'
          : 'Hệ thống đang chờ học sinh mở lại phòng học (tối đa 1 phút xác nhận trước khi tính tạm rời phòng).';
      }

      banner.appendChild(title);
      banner.appendChild(detail);
    }

    async function syncStatus() {
      if (reloading) return;
      try {
        const res = await fetch(statusUrl, {
          cache: 'no-store',
          credentials: 'same-origin',
          headers: { 'Accept': 'application/json' }
        });
        if (res.status === 401 || (res.redirected && (res.url || '').includes('/Account/Login'))) {
          stopAllTimers();
          reloading = true;
          window.__donetBypassLeaveGuard = true;
          if (typeof window.showToast === 'function') {
            window.showToast('Phiên đăng nhập đã hết hạn. Đang chuyển về trang đăng nhập...', 'error');
          }
          window.setTimeout(function () {
            window.location.replace(role === 'admin' ? '/Admin/Account/Login' : '/Account/Login');
          }, 1200);
          return;
        }
        if (res.status === 403) {
          stopAllTimers();
          return;
        }
        if (res.status === 400 || res.status === 404 || res.status === 409) {
          if (role === 'admin') {
            stopAllTimers();
            return;
          }
          navigateSelfRefresh();
          return;
        }
        if (!res.ok) return;
        const ct = res.headers.get('content-type') || '';
        if (!ct.includes('application/json')) return;
        const data = await res.json();
        if (!data || !data.ok) return;

        const isTerminalNow = Boolean(data.daHoanThanhNghiemThu) ||
          data.trangThai === 'VangMat' ||
          data.trangThaiDatLich === 'DaHuy';
        if (isTerminalNow && statusPollTimer) {
          window.clearInterval(statusPollTimer);
          statusPollTimer = null;
        }

        const selfLeftNow = role === 'student'
          ? Boolean(data.hocSinhDaRoiPhong)
          : role === 'teacher'
            ? Boolean(data.giaoVienDaRoiPhong)
            : false;

        if ((role === 'student' || role === 'teacher') &&
          (Boolean(data.daHoanThanhNghiemThu) !== initialCompleted ||
            isTerminalNow !== initialTerminal ||
            selfLeftNow !== initialSelfLeft ||
            Boolean(data.daCoYeuCauHuy) !== initialHasCancel ||
            (data.trangThaiYeuCauHuy || '') !== initialCancelStatus)) {
          navigateSelfRefresh();
          return;
        }

        applyBadgeState(
          document.getElementById('teacherAttendanceBadge'),
          Boolean(data.giaoVienDaRoiPhong),
          Boolean(data.giaoVienTamMatKetNoi),
          data.gioVaoGiaoVienText
        );
        applyBadgeState(
          document.getElementById('studentAttendanceBadge'),
          Boolean(data.hocSinhDaRoiPhong),
          Boolean(data.hocSinhTamMatKetNoi),
          data.gioVaoHocSinhText
        );

        const headerBadge = document.getElementById('sessionHeaderStatusBadge');
        if (headerBadge && (role === 'admin' || !selfLeftNow)) {
          if (role === 'admin' && !data.daHoanThanhNghiemThu && (data.giaoVienDaRoiPhong || data.hocSinhDaRoiPhong)) {
            headerBadge.className = 'badge bg-warning-subtle text-dark border border-warning';
            headerBadge.textContent = (data.giaoVienDaRoiPhong && data.hocSinhDaRoiPhong)
              ? 'GV & HS đang tạm rời phòng'
              : data.giaoVienDaRoiPhong
                ? 'GV đang tạm rời phòng'
                : 'HS đang tạm rời phòng';
          } else {
            if (data.trangThaiBadgeClass) {
              headerBadge.className = 'badge ' + data.trangThaiBadgeClass;
            }
            if (data.trangThaiText) {
              headerBadge.textContent = data.trangThaiText;
            }
          }
        }

        if (role === 'admin') {
          applyAdminLeaveBadge(
            document.getElementById('adminTeacherLeaveBadge'),
            Boolean(data.giaoVienDaRoiPhong),
            Boolean(data.giaoVienTamMatKetNoi)
          );
          applyAdminLeaveBadge(
            document.getElementById('adminStudentLeaveBadge'),
            Boolean(data.hocSinhDaRoiPhong),
            Boolean(data.hocSinhTamMatKetNoi)
          );
          const bookingStatusEl = document.getElementById('adminBookingStatusText');
          if (bookingStatusEl && data.trangThaiDatLichText) {
            bookingStatusEl.textContent = data.trangThaiDatLichText;
          }
          const completedEl = document.getElementById('adminCompletedText');
          if (completedEl) {
            completedEl.textContent = data.coViPhamHoacVangMat
              ? (data.nhanTrangThaiDong || 'Đã đóng (vắng mặt)')
              : data.daHoanThanhNghiemThu
                ? 'Đã hoàn thành'
                : 'Chưa hoàn thành';
          }
          const actualStartEl = document.getElementById('adminActualStart');
          if (actualStartEl && data.batDauThucTeText) {
            actualStartEl.textContent = data.batDauThucTeText;
          }
          const actualEndEl = document.getElementById('adminActualEnd');
          if (actualEndEl && data.ketThucThucTeText) {
            actualEndEl.textContent = data.ketThucThucTeText;
          }
          const notesEl = document.getElementById('adminSessionNotes');
          if (notesEl) {
            notesEl.textContent = (data.ghiChuBuoiHoc && String(data.ghiChuBuoiHoc).trim())
              ? data.ghiChuBuoiHoc
              : 'Chưa có ghi chú buổi học.';
          }
          const teacherLeaveTimeEl = document.getElementById('adminTeacherLeaveTime');
          if (teacherLeaveTimeEl) {
            const txt = data.thoiGianRoiPhongGiaoVienText || '';
            teacherLeaveTimeEl.textContent = txt;
            teacherLeaveTimeEl.classList.toggle('d-none', !txt);
          }
          const studentLeaveTimeEl = document.getElementById('adminStudentLeaveTime');
          if (studentLeaveTimeEl) {
            const txt = data.thoiGianRoiPhongHocSinhText || '';
            studentLeaveTimeEl.textContent = txt;
            studentLeaveTimeEl.classList.toggle('d-none', !txt);
          }
          return;
        }

        renderPartnerBanner(data);
      } catch (_) { /* noop */ }
    }

    initPartnerBannerFromSsr();
    window.addEventListener('donet:notification-refresh', syncStatus);
    window.addEventListener('donet:room-force-sync', syncStatus);
    statusPollTimer = window.setInterval(syncStatus, 4000);
    window.setTimeout(syncStatus, 800);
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
      if (year < 1000) return null;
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

    function getDayPeriod(dt) {
      const hour = dt.getHours();
      if (hour < 12) return 'Sáng';
      if (hour < 18) return 'Chiều';
      return 'Tối';
    }

    function formatVn24h(dt) {
      return (
        pad2(dt.getDate()) + '/' +
        pad2(dt.getMonth() + 1) + '/' +
        String(dt.getFullYear()).padStart(4, '0') + ' · ' +
        getDayPeriod(dt) + ' ' +
        pad2(dt.getHours()) + ':' +
        pad2(dt.getMinutes())
      );
    }

    function formatSessionRangePreview(startDt, endDt) {
      const sameDay =
        startDt.getFullYear() === endDt.getFullYear() &&
        startDt.getMonth() === endDt.getMonth() &&
        startDt.getDate() === endDt.getDate();

      if (sameDay) {
        const startPeriod = getDayPeriod(startDt);
        const endPeriod = getDayPeriod(endDt);
        const dateStr =
          pad2(startDt.getDate()) + '/' +
          pad2(startDt.getMonth() + 1) + '/' +
          String(startDt.getFullYear()).padStart(4, '0');
        const startTime = pad2(startDt.getHours()) + ':' + pad2(startDt.getMinutes());
        const endTime = pad2(endDt.getHours()) + ':' + pad2(endDt.getMinutes());
        return startPeriod === endPeriod
          ? dateStr + ' · ' + startPeriod + ' ' + startTime + ' – ' + endTime
          : dateStr + ' · ' + startPeriod + ' ' + startTime + ' – ' + endPeriod + ' ' + endTime;
      }

      return formatVn24h(startDt) + ' – ' + formatVn24h(endDt);
    }

    ['addSlotModal', 'editSlotModal'].forEach(function (modalId) {
      const modal = document.getElementById(modalId);
      if (!modal) return;
      const startInput = modal.querySelector('input[name="thoiGianBatDau"]');
      const endInput = modal.querySelector('input[name="thoiGianKetThuc"]');
      if (!startInput || !endInput) return;

      let previewEl = modal.querySelector('[data-slot-sync-preview], [data-schedule-preview]');
      if (!previewEl) {
        previewEl = document.createElement('div');
        previewEl.className = 'form-text small text-muted mb-3';
        previewEl.setAttribute('data-schedule-preview', '');
        const rowContainer = startInput.closest('.row') || endInput.parentElement;
        if (rowContainer && rowContainer.parentElement) {
          rowContainer.parentElement.insertBefore(previewEl, rowContainer.nextSibling);
        }
      }

      const MIN_DURATION_MS = 45 * 60 * 1000;
      const MAX_DURATION_MS = 105 * 60 * 1000;
      const DEFAULT_DURATION_MS = 90 * 60 * 1000;
      let durationMs = DEFAULT_DURATION_MS;
      let lastStartValue = startInput.value || '';

      function validateDurationBounds() {
        const startDt = parseLocalDateTime(startInput.value);
        const endDt = parseLocalDateTime(endInput.value);
        if (!startDt || !endDt) {
          endInput.setCustomValidity('');
          return true;
        }
        const diffMs = endDt.getTime() - startDt.getTime();
        if (diffMs < MIN_DURATION_MS) {
          endInput.setCustomValidity('Thời lượng một ca dạy tối thiểu phải từ 45 phút trở lên.');
          return false;
        }
        if (diffMs > MAX_DURATION_MS) {
          endInput.setCustomValidity('Thời lượng một ca dạy tối đa 1 giờ 45 phút (105 phút).');
          return false;
        }
        endInput.setCustomValidity('');
        return true;
      }

      function updateDurationFromInputs() {
        const startDt = parseLocalDateTime(startInput.value);
        const endDt = parseLocalDateTime(endInput.value);
        if (startDt && endDt) {
          const diffMs = endDt.getTime() - startDt.getTime();
          if (diffMs >= MIN_DURATION_MS && diffMs <= MAX_DURATION_MS) {
            durationMs = diffMs;
          } else if (modalId === 'addSlotModal') {
            durationMs = DEFAULT_DURATION_MS;
          }
        } else if (modalId === 'addSlotModal') {
          durationMs = DEFAULT_DURATION_MS;
        }
        validateDurationBounds();
      }

      function updatePreview() {
        if (!previewEl) return;
        const startDt = parseLocalDateTime(startInput.value);
        const endDt = parseLocalDateTime(endInput.value);
        if (startDt && endDt) {
          const diffMins = Math.round((endDt.getTime() - startDt.getTime()) / 60000);
          if (diffMins < 45 || diffMins > 105) {
            previewEl.textContent = 'Khung giờ: ' + formatSessionRangePreview(startDt, endDt) + ' (' + diffMins + ' phút — cần từ 45 đến 105 phút)';
            previewEl.className = 'form-text small text-danger mb-1';
          } else {
            previewEl.textContent = 'Khung giờ: ' + formatSessionRangePreview(startDt, endDt) + ' (' + diffMins + ' phút)';
            previewEl.className = 'form-text small text-muted mb-1';
          }
        } else {
          previewEl.textContent = '';
          previewEl.className = 'form-text small text-muted mb-1';
        }
      }

      function syncEndTimeFromStart(force) {
        const currentVal = startInput.value || '';
        if (!force && currentVal === lastStartValue) {
          return;
        }
        lastStartValue = currentVal;
        const startDt = parseLocalDateTime(currentVal);
        if (!startDt) {
          validateDurationBounds();
          updatePreview();
          return;
        }
        const effectiveDuration = (durationMs >= MIN_DURATION_MS && durationMs <= MAX_DURATION_MS) ? durationMs : DEFAULT_DURATION_MS;
        const endDt = new Date(startDt.getTime() + effectiveDuration);
        endInput.value = formatIsoLocal(endDt);
        validateDurationBounds();
        updatePreview();
      }

      ['input', 'change'].forEach(function (evt) {
        startInput.addEventListener(evt, function () {
          syncEndTimeFromStart(false);
        });
        endInput.addEventListener(evt, function () {
          updateDurationFromInputs();
          updatePreview();
        });
      });

      if (modalId === 'addSlotModal') {
        modal.addEventListener('show.bs.modal', function () {
          durationMs = DEFAULT_DURATION_MS;
          if (startInput.getAttribute('data-auto-default-start') === 'true') {
            const vnOffsetMs = (420 + new Date().getTimezoneOffset()) * 60 * 1000;
            const freshStart = new Date(Date.now() + vnOffsetMs + 30 * 60 * 1000);
            freshStart.setSeconds(0, 0);
            const freshEnd = new Date(freshStart.getTime() + DEFAULT_DURATION_MS);
            startInput.value = formatIsoLocal(freshStart);
            endInput.value = formatIsoLocal(freshEnd);
            lastStartValue = startInput.value;
            validateDurationBounds();
            updatePreview();
          } else {
            syncEndTimeFromStart(true);
          }
        });
      } else {
        modal.addEventListener('show.bs.modal', function (event) {
          const btn = event.relatedTarget;
          if (btn) {
            const startAttr = btn.getAttribute('data-start-iso') || '';
            const endAttr = btn.getAttribute('data-end-iso') || '';
            if (startAttr) startInput.value = startAttr;
            if (endAttr) endInput.value = endAttr;
          }
          lastStartValue = startInput.value || '';
          updateDurationFromInputs();
          updatePreview();
        });
      }
      updateDurationFromInputs();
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
    initClassroomRealtimeSync();
    initScheduleSlotTimeSync();
  });
})();
