// TV2 — Admin tải video bài giảng từ máy tính lên (Đào tạo → Khóa học → Nội dung).
// Mỗi ô Link video có nút "Tải video lên": chọn file → tải lên /Admin/Courses/UploadVideo (có % tiến độ)
// → điền đường dẫn /uploads/videos/... vào ô Link video. Admin bấm Lưu/Thêm bài học để gắn video vào bài.
(function () {
    'use strict';

    const MAX_BYTES = 200 * 1024 * 1024;
    const ALLOWED = ['.mp4', '.webm'];
    const uploadUrl = document.getElementById('practiceVideoList')?.dataset.uploadUrl || '/Admin/Courses/UploadVideo';

    function setStatus(el, text, kind) {
        el.textContent = text;
        el.classList.remove('d-none', 'text-muted', 'text-danger', 'text-success');
        el.classList.add(kind === 'error' ? 'text-danger' : kind === 'ok' ? 'text-success' : 'text-muted');
    }

    function sizeMb(bytes) {
        return (bytes / 1024 / 1024).toFixed(1) + ' MB';
    }

    function upload(box, file) {
        const urlInput = box.querySelector('input[name="VideoUrl"]');
        const status = box.querySelector('[data-video-status]');
        const form = box.closest('form');
        const token = form?.querySelector('input[name="__RequestVerificationToken"]')?.value;
        const submit = form?.querySelector('button:not([type="button"])');

        const ext = file.name.slice(file.name.lastIndexOf('.')).toLowerCase();
        if (!ALLOWED.includes(ext)) return setStatus(status, 'Chỉ nhận video .mp4 hoặc .webm.', 'error');
        if (file.size > MAX_BYTES) return setStatus(status, `Video ${sizeMb(file.size)} vượt quá 200 MB.`, 'error');
        if (!token) return setStatus(status, 'Thiếu mã bảo mật của form — tải lại trang rồi thử lại.', 'error');

        const data = new FormData();
        data.append('file', file);
        data.append('__RequestVerificationToken', token);

        const xhr = new XMLHttpRequest();
        xhr.open('POST', uploadUrl);
        xhr.setRequestHeader('X-Requested-With', 'XMLHttpRequest');
        xhr.upload.onprogress = e => {
            if (e.lengthComputable) setStatus(status, `Đang tải "${file.name}" lên… ${Math.round(e.loaded * 100 / e.total)}%`, 'info');
        };
        xhr.onload = () => {
            if (submit) submit.disabled = false;
            let body = null;
            try { body = JSON.parse(xhr.responseText); } catch { /* không phải JSON */ }
            if (xhr.status === 200 && body?.url) {
                urlInput.value = body.url;
                setStatus(status, `Đã tải lên ${sizeMb(file.size)}. Bấm Lưu để gắn video vào bài học.`, 'ok');
            } else if (xhr.status === 413) {
                setStatus(status, 'Video quá lớn (tối đa 200 MB).', 'error');
            } else {
                setStatus(status, body?.error || `Tải video thất bại (mã ${xhr.status}).`, 'error');
            }
        };
        xhr.onerror = () => {
            if (submit) submit.disabled = false;
            setStatus(status, 'Mất kết nối khi tải video. Thử lại.', 'error');
        };

        if (submit) submit.disabled = true; // tránh lưu bài khi video chưa tải xong
        setStatus(status, `Đang tải "${file.name}" lên… 0%`, 'info');
        xhr.send(data);
    }

    document.addEventListener('change', e => {
        const input = e.target;
        if (!(input instanceof HTMLInputElement) || !input.matches('[data-video-file]')) return;
        const box = input.closest('[data-video-upload]');
        const file = input.files?.[0];
        input.value = ''; // cho phép chọn lại cùng file
        if (box && file) upload(box, file);
    });
})();
