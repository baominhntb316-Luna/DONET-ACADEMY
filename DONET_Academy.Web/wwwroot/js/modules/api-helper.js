// ========================================================
// DONET ACADEMY — MODULAR FRONTEND BFF AJAX HELPER (evolve_01)
// Dùng chung cho TV1–TV5 khi gọi AJAX vào Frontend MVC Actions.
// Tự động gắn AntiForgeryToken, không bao giờ chạm vào Bearer Token.
// ========================================================
window.DonetApi = (function () {
  function getAntiForgeryToken(root = document) {
    const input = root.querySelector('input[name="__RequestVerificationToken"]');
    return input ? input.value : '';
  }

  async function request(method, url, payload = null, options = {}) {
    const headers = {
      'Accept': 'application/json',
      ...(options.headers || {})
    };

    const token = options.token || getAntiForgeryToken();
    if (token && method !== 'GET') {
      headers['RequestVerificationToken'] = token;
    }

    const fetchOpts = {
      method,
      headers,
      credentials: 'same-origin'
    };

    if (payload !== null && method !== 'GET') {
      headers['Content-Type'] = 'application/json';
      fetchOpts.body = JSON.stringify(payload);
    }

    try {
      const response = await fetch(url, fetchOpts);
      let data = null;
      const contentType = response.headers.get('content-type') || '';
      if (contentType.includes('application/json')) {
        data = await response.json();
      }

      if (!response.ok) {
        const msg = (data && (data.error || data.message)) || 'Không thể thực hiện thao tác. Vui lòng thử lại.';
        if (options.toastOnError !== false && typeof window.showToast === 'function') {
          window.showToast(msg, 'error');
        }
        return { ok: false, status: response.status, data, error: msg };
      }

      return { ok: true, status: response.status, data, error: '' };
    } catch {
      const msg = 'Mất kết nối tới máy chủ. Vui lòng kiểm tra mạng và thử lại.';
      if (options.toastOnError !== false && typeof window.showToast === 'function') {
        window.showToast(msg, 'error');
      }
      return { ok: false, status: 0, data: null, error: msg };
    }
  }

  return {
    get: (url, opts) => request('GET', url, null, opts),
    post: (url, body, opts) => request('POST', url, body, opts),
    put: (url, body, opts) => request('PUT', url, body, opts),
    del: (url, opts) => request('DELETE', url, null, opts),
    getAntiForgeryToken
  };
})();
