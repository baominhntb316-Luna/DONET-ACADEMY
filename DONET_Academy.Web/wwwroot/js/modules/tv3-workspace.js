import {host,root,status,el,button,select} from './tv3-controls.js';

export function subjectWorkspace(subjects,build) {
    const bar=el('div',null,root); bar.className='subject-toolbar';
    if(!subjects.length) {
        el('strong','Chưa có môn học khả dụng.',bar);
        el('span','Kiểm tra trạng thái duyệt môn dạy trong hồ sơ.',bar);
        return;
    }
    const body=el('div',null,root);
    const role=host.dataset.page==='admin'?'admin':'teacher';
    const key='tv3:teaching-subject:'+role+':'+host.dataset.account;
    let remembered;
    try { remembered=Number(localStorage.getItem(key)); } catch {}
    let active=subjects.find(s=>s.id===remembered);
    function choose() {
        bar.replaceChildren();
        const picker=select(bar,'Chọn môn làm việc',subjects);
        picker.prepend(new Option('Chọn môn…',''));
        picker.value=active?String(active.id):'';
        const apply=button(bar,'Dùng môn này',()=>open(subjects.find(s=>s.id===+picker.value)));
        apply.disabled=!picker.value;
        picker.onchange=()=>{apply.disabled=!picker.value;};
        if(active) button(bar,'Hủy',locked);
    }
    function locked() {
        bar.replaceChildren();
        const label=el('label','Môn đang làm việc',bar); label.className='subject-caption';
        const value=el('input',null,label); value.className='locked-subject';
        value.value=active.name; value.disabled=true;
        if(subjects.length>1) button(bar,'Đổi môn',choose);
    }
    function open(subject) {
        if(!subject) return;
        if(active && active.id!==subject.id && body.querySelector('[data-dirty]') &&
            !confirm('Đổi môn và bỏ phần đang nhập?')) return locked();
        if(active===subject && body.childElementCount) return locked();
        active=subject;
        try { localStorage.setItem(key,String(active.id)); } catch {}
        locked(); body.replaceChildren(); status.textContent=''; build(body,active);
    }
    if(active || subjects.length===1) open(active??subjects[0]); else choose();
}

export function tabs(parent,labels) {
    const nav=el('div',null,parent); nav.className='work-tabs'; nav.setAttribute('role','tablist');
    nav.setAttribute('aria-label','Thao tác theo môn');
    const panes={},buttons={};
    const names=Object.keys(labels);
    function show(name,focus=true) {
        for(const id of names) {
            panes[id].hidden=id!==name;
            buttons[id].setAttribute('aria-selected',String(id===name));
            buttons[id].tabIndex=id===name?0:-1;
        }
        if(focus) buttons[name].focus();
    }
    for(const [name,label] of Object.entries(labels)) {
        const b=el('button',label,nav); b.type='button'; b.setAttribute('role','tab');
        b.id='tv3-tab-'+name;
        const p=el('div',null,parent); p.id='tv3-pane-'+name; p.setAttribute('role','tabpanel');
        b.setAttribute('aria-controls',p.id); p.setAttribute('aria-labelledby',b.id);
        b.onclick=()=>{show(name);status.textContent='';};
        b.onkeydown=e=>{
            const i=names.indexOf(name), index={ArrowRight:(i+1)%names.length,ArrowLeft:(i+names.length-1)%names.length,Home:0,End:names.length-1}[e.key];
            if(index===undefined) return;
            e.preventDefault(); buttons[names[index]].click(); buttons[names[index]].focus();
        };
        panes[name]=p; buttons[name]=b;
    }
    show(names[0],false);
    return {panes,show};
}

export function entry(parent,title,summary) {
    const row=el('article',null,parent); row.className='staff-entry';
    el('h3',title,row);
    if(summary) el('p',summary,row).className='study-meta';
    return row;
}

export function trackEditor(form) {
    form.addEventListener('input',e=>{if(e.target.type!=='search') form.dataset.dirty='';});
}

export function mayReplace(parent) {
    return !parent.querySelector('[data-dirty]') || confirm('Bỏ thay đổi chưa lưu để mở mục khác?');
}
