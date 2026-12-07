export function layout(host,page) {
    const sheet=document.createElement('link');
    sheet.rel='stylesheet'; sheet.href='/css/examination.css'; document.head.append(sheet);
    const title=host.querySelector('h1');
    const heading=document.createElement('header'); heading.className='study-heading';
    title.before(heading); heading.append(title);
    const tips={exams:'Chọn một đề để luyện tập. Bạn có thể làm tiếp lượt đang mở hoặc xem lời giải sau khi nộp.',
        assignments:'Mở bài giáo viên đã giao để làm bài, xem hạn nộp và kết quả chấm.',
        missions:'Theo dõi việc đã hoàn thành và nhận điểm kinh nghiệm (XP) khi đủ mục tiêu.',
        bank:'Soạn câu hỏi, ghép thành đề và xuất bản cho người học.',
        grading:'Chọn người nhận để giao bài hoặc mở bài đã nộp để chấm điểm.',
        admin:'Chọn nội dung cần quản lý bên dưới.'};
    const intro=document.createElement('p'); intro.textContent=tips[page]; heading.append(intro);
    const art=document.createElement('span'); art.className='study-paper'; art.setAttribute('aria-hidden','true');heading.append(art);
    const student=[['exams','Luyện thi','/Student/Exams'],['assignments','Bài tập','/Student/Assignments'],['missions','Nhiệm vụ XP','/Student/Missions']];
    const teacher=[['bank','Ngân hàng đề','/Teacher/ExamBank'],['grading','Giao và chấm bài','/Teacher/Grading']];
    const links=student.some(x=>x[0]===page)?student:teacher.some(x=>x[0]===page)?teacher:[];
    if(links.length) {
        const nav=document.createElement('nav');nav.className='study-nav';nav.setAttribute('aria-label','Chức năng học tập');
        links.forEach(([id,label,url])=>{const a=document.createElement('a');a.href=url;a.textContent=label;
            if(page===id) a.setAttribute('aria-current','page');nav.append(a);});
        heading.before(nav);
    }
    return (name,description)=>{title.textContent=name;intro.textContent=description;};
}
