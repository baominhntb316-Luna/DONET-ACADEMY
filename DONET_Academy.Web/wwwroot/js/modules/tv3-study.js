import { layout } from './tv3-layout.js';
import { examDraft } from './tv3-exam-draft.js';
import {host,root,status,api,el,panel,button,field,select} from './tv3-controls.js';
import {subjectWorkspace, tabs, entry, trackEditor, mayReplace} from './tv3-workspace.js';
import {buildBank} from './tv3-authoring.js';
const page = host.dataset.page;
const setHeading=layout(host,page);
const defaultHeading=host.querySelector('h1').textContent;
const defaultTip=host.querySelector('.study-heading p').textContent;
let viewVersion=0;
function navigate(hash) { location.hash=hash; }
async function saved(path,body,update=false) {
    await api(path,body,update); await render(++viewVersion); status.textContent='Đã lưu.';
}
async function start(examId,assignmentId=null) {
    const data=await api('exams/'+examId+'/attempts',{assignmentId});
    navigate('room/'+data.id);
}
async function historyList(examNames=new Map(), recent=null, view=viewVersion) {
    const rows=recent??await api('attempts');
    if(view!==viewVersion) return;
    const box=panel('Lịch sử làm bài');
    if(!rows.length) el('p','Chưa có lượt thi.',box);
    for(const row of rows) {
        const line=el('article',null,box); line.className='study-row';
        const info=el('div',null,line); el('h3',examNames.get(row.examId)??('Lượt thi '+row.id),info);
        el('p',(page==='admin'?row.student+' · ':'')+(row.submitted?'Đã nộp · '+row.score+' điểm':row.expired?'Đã hết giờ':'Đang làm')+' · Lượt '+row.id,info).className='study-meta';
        if(row.submitted) button(line,'Xem kết quả',()=>navigate('result/'+row.id));
        else if(page==='exams' && (!row.expired || row.hasDraft)) button(line,row.expired?'Chấm bản đã lưu':'Làm tiếp',()=>navigate('room/'+row.id));
    }
}
let timer;
let roomEvents;
function questionImage(parent,url) {
    if (!url) return;
    const image=el('img',null,parent);
    image.alt='Hình minh họa của câu hỏi'; image.style.maxWidth='100%'; image.src=url;
}
async function room(id, view=viewVersion) {
    const data=await api('attempts/'+id);
    if(view!==viewVersion || location.hash !== '#room/'+id) return;
    const key='tv3:draft:'+data.student+':'+id;
    function discardDraft() { try { sessionStorage.removeItem(key+':pending'); localStorage.removeItem(key); } catch {} }
    if(data.submitted) {discardDraft(); return navigate('result/'+id);}
    function showExpired() {
        clearInterval(timer);
        root.replaceChildren();
        discardDraft();
        setHeading(data.title,'Thời gian làm bài đã kết thúc.');
        const ended=panel('Lượt thi đã hết hạn');
        el('p','Hệ thống chưa ghi nhận bài nộp trong thời gian làm bài.',ended);
        button(ended,'Về danh sách',()=>navigate('')).classList.add('primary');
    }
    if(data.expired && data.draft?.length) {
        await api('attempts/'+id+'/submit',{answers:[]});
        if(view!==viewVersion) return;
        discardDraft(); return navigate('result/'+id);
    }
    if(data.expired) return showExpired();
    setHeading(data.title,'Hết giờ, hệ thống chấm các đáp án đã được máy chủ lưu.'+
        (data.assignmentId?' Khi nộp, bài được gửi cho giáo viên.':''));
    const box=panel('Bài làm của bạn');
    const tools=el('div',null,box);tools.className='study-tools';
    const count=el('strong','',tools), clock=el('strong','',tools);
    const jump=el('nav',null,box);jump.className='jump-list';jump.setAttribute('aria-label','Chuyển đến câu hỏi');
    const jumps=[];
    const radios=[];
    const draft=examDraft(data,key,change=>api('attempts/'+id+'/choice',change),()=>box.isConnected);
    function updateCount() {
        const answered=data.questions.filter(q=>draft.selected(q.id)!==null).length;
        count.textContent='Đã chọn '+answered+'/'+data.questions.length+' câu';
        jumps.forEach(({q,i,btn})=>{
            const done=draft.selected(q.id)!==null;
            btn.classList.toggle('answered',done);btn.textContent=(i+1)+(done?' ✓':'');
            btn.setAttribute('aria-label','Đến câu '+(i+1)+(done?', đã chọn':', còn trống'));
        });
        for(const {q,o,option} of radios) option.checked=draft.selected(q.id)===o.id;
        return answered;
    }
    const syncNotice=el('p','',box); syncNotice.setAttribute('role','status');
    const retry=button(box,'Thử lưu lại',()=>saveDraft());
    retry.hidden=true;
    let sync;
    async function synchronize() {
        try {
            syncNotice.textContent='Đang lưu đáp án…';
            await draft.flush();
            syncNotice.textContent='Đã lưu đáp án trên máy chủ.';
            retry.hidden=true;
            return true;
        } catch(error) {
            if(error.status===409 && box.isConnected) {
                const latest=await api('attempts/'+id).catch(()=>null);
                if(latest && box.isConnected) {
                    if(latest.submitted || latest.expired) { await render(); return false; }
                    draft.acceptServer(latest.draft,error.questionId);
                    updateCount();
                    const number=1+data.questions.findIndex(q=>q.id===error.questionId);
                    syncNotice.textContent='Câu '+number+' vừa được sửa ở tab khác. Đã hiển thị đáp án trên máy chủ. Bạn có thể chọn lại.';
                    retry.hidden=!draft.hasPending();
                    return false;
                }
            }
            syncNotice.textContent='Chưa lưu được đáp án trên máy chủ. Giữ tab này mở và thử lưu lại trước hạn.';
            retry.hidden=false;
            return false;
        }
    }
    function saveDraft() {
        sync ??= synchronize().finally(()=>{sync=undefined;});
        return sync;
    }
    data.questions.forEach((q,i)=>{
        const group=el('fieldset',null,box);group.className='study-question';group.tabIndex=-1;
        el('legend','Câu '+(i+1)+'. '+q.text,group);
        questionImage(group,q.image);
        const btn=el('button','',jump);btn.type='button';btn.onclick=()=>group.focus();
        jumps.push({q,i,btn});
        for(const o of q.options) {
            const label=el('label',null,group); label.className='study-option';
            const option=el('input',null,label); option.type='radio'; option.name='q'+q.id;
            radios.push({q,o,option}); label.append(' '+o.text);
            option.onchange=()=>{
                if(expired) return;
                try { draft.choose(q.id,o.id); } catch { status.textContent='Trình duyệt không giữ được nháp khi tải lại. Hãy chờ đồng bộ.'; }
                updateCount(); saveDraft();
            };
        }
    });
    updateCount();
    if(draft.hasPending()) saveDraft();
    let expired=false;
    let sending=false;
    roomEvents=new AbortController();
    window.addEventListener('online',()=>{
        if(expired) submit(true).catch(e=>status.textContent=e.message);
        else if(draft.hasPending()) saveDraft();
    },{signal:roomEvents.signal});
    async function submit(timedOut=false) {
        if(sending) return;
        sending=true;
        if(timedOut) { expired=true; retry.hidden=true; }
        radios.forEach(({option})=>option.disabled=true);
        try {
            let body={answers:[]};
            if(!timedOut && !expired) {
                if((sync || draft.hasPending()) && !await saveDraft()) return;
                const latest=await api('attempts/'+id);
                if(!box.isConnected) return;
                if(latest.submitted) {discardDraft(); return navigate('result/'+id);}
                if(!latest.expired) {
                    draft.acceptServer(latest.draft);
                    const missing=data.questions.length-updateCount();
                    if(!confirm(missing?'Còn '+missing+' câu trống. Nộp bài với các câu này được 0 điểm?':'Bạn đã trả lời đủ. Nộp bài để xem kết quả?')) return;
                    body.expectedDraft=latest.draft;
                }
            }
            await api('attempts/'+id+'/submit',body);
            discardDraft(); if(box.isConnected) navigate('result/'+id);
        } catch(error) {
            const actual=await api('attempts/'+id).catch(()=>null);
            if(!box.isConnected) return;
            if(actual?.submitted) { discardDraft(); navigate('result/'+id); return; }
            if(actual?.expired && !actual.draft.length) return showExpired();
            if(actual && error.status===409 && !expired) {
                draft.acceptServer(actual.draft); updateCount();
                throw Error('Đáp án đã thay đổi. Hãy kiểm tra lại các câu đã chọn rồi bấm nộp.');
            }
            if(expired) {
                syncNotice.textContent='Đang chờ kết nối để xác nhận bài nộp.';
                submitBtn.textContent='Kiểm tra trạng thái bài nộp';
                throw Error('Đang chờ kết nối để xác nhận bài nộp.');
            }
            throw error;
        } finally {
            sending=false;
            if(!expired) radios.forEach(({option})=>option.disabled=false);
        }
    }
    const submitBtn=button(box,data.assignmentId?'Nộp bài cho giáo viên':'Nộp bài thi',()=>submit(expired));
    submitBtn.classList.add('primary');
    const deadline=performance.now()+Date.parse(data.expires)-Date.parse(data.serverNow);
    function tick() {
        const seconds=Math.max(0,Math.ceil((deadline-performance.now())/1000));
        clock.textContent='Thời gian còn lại '+Math.floor(seconds/60)+':'+String(seconds%60).padStart(2,'0');
        clock.classList.toggle('time-low',seconds<=60);
        if(seconds===0) {
            clearInterval(timer);
            expired=true; retry.hidden=true;
            radios.forEach(({option})=>option.disabled=true);
            if(!sending) submit(true).catch(e=>status.textContent=e.message);
        }
    }
    timer=setInterval(tick,500); tick();
}
async function result(id, view=viewVersion) {
    const r=await api('attempts/'+id+'/result');
    if(view!==viewVersion) return;
    const box=panel(r.title);
    setHeading('Kết quả bài thi',r.title);
    el('strong',r.score+'/'+r.maxScore+' điểm',box).className='score-value';
    if(r.assignmentId) {
        el('p',r.delivered?'Đã gửi bài cho giáo viên.':'Bài thi đã chấm. Bài tập chưa được gửi cho giáo viên.',box);
        if(!r.delivered && (page==='assignments'||page==='exams'))
            button(box,'Nộp bài cho giáo viên',()=>saved('assignments/'+r.assignmentId+'/submissions',{attemptId:+id})).classList.add('primary');
    }
    el('p','Trả lời đúng '+r.correct+' trong '+r.total+' câu. Mở từng câu để xem lời giải.',box);
    for(const [index,q] of r.questions.entries()) {
        const item=el('details',null,box);item.className='review-answer';
        const summary=el('summary',null,item);
        const state=q.selected==null?'skipped':(q.isCorrect??(q.points>0))?'correct':'incorrect';
        const labels={skipped:'– Bỏ trống',correct:'✓ Đúng',incorrect:'✕ Sai'};
        item.classList.add('result-'+state);
        el('span',labels[state],summary).className='study-state '+state;
        summary.append(' Câu '+(index+1)+'. '+q.text);
        questionImage(item,q.image);
        if(state!=='correct') el('p',(state==='incorrect'?'✕ ':'')+'Bạn chọn: '+(q.selected??'Bỏ trống'),item).className='answer-'+state;
        el('p','✓ Đáp án đúng: '+q.answer,item).className='answer-correct';
        el('p',q.explanation+' · '+Number(q.points.toFixed(2))+' điểm',item);
    }
    button(box,'Quay lại danh sách',()=>navigate(page==='admin'?(location.hash.endsWith('/grading')?'grading':'history'):''));
}
async function assignmentList(staff=false, view=viewVersion, preloaded=null, parent=root) {
    const rows=preloaded??await api('assignments');
    if(view!==viewVersion) return;
    if(!rows.length) el('p','Chưa có bài tập.',panel('Danh sách bài tập',parent));
    for(const row of rows) {
        const box=panel(row.title,parent); el('p',row.instructions,box);
        el('p','Hạn nộp '+new Date(/Z$/.test(row.due)?row.due:row.due+'Z').toLocaleString('vi-VN'),box);
        const overdue=Date.parse(row.due.replace(/Z?$/,'Z'))<Date.now();
        if(!staff && !row.submissions.length && overdue) el('strong','Đã hết hạn nộp',box);
        if(!staff && !row.submissions.length && !overdue) {
            if(row.examId) {
                if(!row.attemptId) button(box,'Làm bài thi của bài tập',()=>start(row.examId,row.id)).classList.add('primary');
                if(row.attemptId) {
                    el('p','Đã làm xong đề. Bấm xác nhận để gửi bài tập cho giáo viên.',box);
                    button(box,'Xác nhận nộp bài tập',()=>saved('assignments/'+row.id+'/submissions',{attemptId:row.attemptId})).classList.add('primary');
                }
            } else {
                const essay=field(box,'Nội dung bài nộp','textarea');
                const key='tv3:essay:'+host.dataset.account+':'+row.id;
                const notice=el('small','',box);
                try { essay.value=localStorage.getItem(key)??''; } catch {}
                if(essay.value) notice.textContent='Đã khôi phục nháp trên máy này.';
                essay.oninput=()=>{
                    try { localStorage.setItem(key,essay.value); notice.textContent='Đã lưu nháp trên máy này.'; }
                    catch { notice.textContent='Trình duyệt chưa lưu được nháp. Giữ trang mở đến khi nộp.'; }
                };
                button(box,'Nộp bài tập',async()=>{
                    if(!essay.value.trim()){essay.focus();throw Error('Nhập lời giải trước khi nộp bài.');}
                    await api('assignments/'+row.id+'/submissions',{essay:essay.value});
                    try { localStorage.removeItem(key); } catch {}
                    await render(); status.textContent='Đã gửi bài tự luận cho giáo viên.';
                }).classList.add('primary');
            }
        }
        if(staff && !row.submissions.length) el('p','Chưa có bài nộp.',box);
        for(const sub of row.submissions) {
            el('h3','Bài nộp của '+sub.student,box).className='h6 mt-3';
            if(sub.essay) el('p',sub.essay,box);
            if(sub.attemptId) button(box,'Bài thi liên kết',()=>navigate('result/'+sub.attemptId+(page==='admin'?'/grading':'')));
            const gradeLabel=el('p',sub.score===null?'Chờ chấm':'Điểm '+sub.score+'/10 · '+sub.comment,box);
            if(staff) {
                const grading=el('fieldset',null,box); trackEditor(grading);
                const score=field(grading,'Điểm (0–10)','number',sub.score??''), comment=field(grading,'Nhận xét','textarea',sub.comment??'');
                score.min='0'; score.max='10'; score.step='any';
                button(grading,'Lưu điểm',async()=>{
                    if(score.value==='' || !Number.isFinite(+score.value) || +score.value<0 || +score.value>10) {score.focus();throw Error('Nhập điểm từ 0 đến 10.');}
                    const submitted={score:+score.value,comment:comment.value,revision:sub.revision};
                    grading.disabled=true;
                    try {
                        await api('submissions/'+sub.id+'/grade',submitted,true);
                        sub.revision=submitted.revision+1; sub.score=submitted.score; sub.comment=submitted.comment;
                        gradeLabel.textContent='Điểm '+sub.score+'/10 · '+sub.comment;
                        delete grading.dataset.dirty;
                        status.textContent='Đã lưu điểm.';
                    } catch(error) {
                        if(error.status===409) throw Error('Điểm đã được sửa ở phiên khác. Tải lại trang để xem điểm mới trước khi chấm tiếp.');
                        throw error;
                    } finally {
                        grading.disabled=false;
                    }
                });
            }
        }
    }
}
async function assignmentsStaff(view=viewVersion) {
    const subjects=await api(page==='admin'?'subjects':'teaching-subjects');
    if(view!==viewVersion) return;
    if(!subjects.length) {subjectWorkspace(subjects,()=>{});return;}
    const [roster,exams,rows]=await Promise.all([api('roster'),api('exams'),api('assignments')]);
    if(view!==viewVersion) return;
    subjectWorkspace(subjects,(parent,subject)=>{
        const {panes,show}=tabs(parent,{assign:'Giao bài mới',assigned:'Bài đã giao',grade:'Chấm bài'});
        const edit=el('div',null,panes.assigned);
        const list=panel('Danh sách bài đã giao',panes.assigned), cards=el('div',null,list);
        button(panes.grade,'Tải lại bài nộp',async()=>{
            if(!mayReplace(panes.grade)) return;
            const latest=await api('assignments');
            rows.splice(0,rows.length,...latest); draw(); drawGrades();
        });
        const gradeList=el('div',null,panes.grade);
        function form(parent,row=null) {
            parent.replaceChildren();
            const box=panel(row?'Chỉnh sửa bài giao':'Giao bài mới',parent);
            const fields=el('fieldset',null,box); trackEditor(fields);
            const title=field(fields,'Tiêu đề','text',row?.title??''); title.required=true; title.maxLength=200;
            const teacher=page==='admin'?select(fields,'Giáo viên phụ trách',roster.teachers):null;
            if(teacher && row) teacher.value=row.teacherId;
            const exam=select(fields,'Loại bài',[{id:'',name:'Tự luận văn bản'},...exams
                .filter(e=>e.subjectId===subject.id && e.published).map(e=>({id:e.id,name:e.title}))]);
            if(row?.examId) {
                if(!Array.from(exam.options).some(o=>+o.value===row.examId))
                    exam.add(new Option('Giữ đề đã giao #'+row.examId,row.examId));
                exam.value=row.examId;
            }
            const due=field(fields,'Hạn nộp theo giờ địa phương','datetime-local'); due.required=true;
            if(row) {
                const time=new Date(row.due.replace(/Z?$/,'Z'));
                due.value=new Date(time-time.getTimezoneOffset()*60000).toISOString().slice(0,16);
            }
            const instructions=field(fields,'Hướng dẫn','textarea',row?.instructions??'');
            const recipients=el('fieldset',null,fields); el('legend','Người nhận bài',recipients).className='h6';
            const list=el('div',null,recipients);list.className='recipient-list';
            const students=roster.students.map(s=>{
                const label=el('label',null,list), input=el('input',null,label);
                input.type='checkbox';input.value=s.id;input.checked=row?.recipients.includes(s.id)??false;
                label.append(s.name);return input;
            });
            button(fields,row?'Lưu chỉnh sửa':'Giao bài',async()=>{
                if(!title.reportValidity() || !due.reportValidity()) return;
                if(new Date(due.value)<=new Date()) throw Error('Chọn hạn nộp trong tương lai.');
                const selected=students.filter(s=>s.checked).map(s=>+s.value);
                if(!selected.length) throw Error('Chọn ít nhất một người nhận bài.');
                fields.disabled=true;
                try {
                    const payload={title:title.value.trim(),subjectId:subject.id,teacherId:teacher?+teacher.value:null,
                        students:selected,examId:exam.value?+exam.value:null,previousExamId:row?.examId??null,revision:row?.revision,
                        due:new Date(due.value).toISOString(),instructions:instructions.value};
                    const result=await api('assignments'+(row?'/'+row.id:''),payload,!!row);
                    const updated={...row,...payload,...result,recipients:selected,submissions:row?.submissions??[]};
                    if(row){rows[rows.findIndex(r=>r.id===row.id)]=updated; edit.replaceChildren();}
                    else {rows.unshift(updated);form(panes.assign);}
                    draw();show('assigned');status.textContent=row?'Đã lưu chỉnh sửa.':'Đã giao bài.';
                } finally {fields.disabled=false;}
            }).classList.add('primary');
            if(row) button(fields,'Đóng chỉnh sửa',()=>{if(mayReplace(edit)) edit.replaceChildren();});
        }
        function draw() {
            cards.replaceChildren();
            const visible=rows.filter(r=>r.subjectId===subject.id);
            if(!visible.length) el('p','Chưa có bài giao cho môn này.',cards);
            for(const row of visible) {
                const card=entry(cards,row.title,(row.examId?'Đề trắc nghiệm':'Tự luận')+' · '+row.recipients.length+' học sinh · '+row.submissions.length+' bài nộp');
                el('p','Hạn nộp '+new Date(row.due.replace(/Z?$/,'Z')).toLocaleString('vi-VN'),card);
                if(row.instructions) el('p',row.instructions,card);
                if(row.submissions.length) el('p','Đã có bài nộp · Chỉ xem',card);
                else if(row.hasStarted) el('p','Đã có học sinh bắt đầu làm · Chỉ xem',card);
                else button(card,'Sửa bài giao',()=>{
                    if(mayReplace(edit)){form(edit,row);edit.querySelector('input').focus();}
                });
            }
        }
        function drawGrades(){
            gradeList.replaceChildren();
            const submitted=rows.filter(r=>r.subjectId===subject.id && r.submissions.length);
            if(submitted.length) assignmentList(true,view,submitted,gradeList);
            else el('p','Chưa có bài nộp để chấm.',panel('Chấm bài',gradeList));
        }
        form(panes.assign);draw();drawGrades();
    });
}
async function bank(view=viewVersion) {
    const [subjects,questions,exams]=await Promise.all([api(page==='admin'?'subjects':'teaching-subjects'),api('questions'),api('exams')]);
    if(view===viewVersion) subjectWorkspace(subjects,(parent,subject)=>buildBank(parent,subject,questions,exams));
}
async function settings(view=viewVersion) {
    const data=await api('settings');
    if(view!==viewVersion) return;
    const box=panel('Nhiệm vụ ngày');
    const form=el('fieldset',null,box);
    const template=select(form,'Mẫu nhiệm vụ',[{id:0,name:'Tạo mẫu mới'},...data.templates]);
    const name=field(form,'Tên nhiệm vụ'), condition=select(form,'Điều kiện',data.conditions);
    const defaultTarget=field(form,'Số lần cần hoàn thành mặc định','number',1);
    defaultTarget.min='1'; defaultTarget.max='2147483647'; defaultTarget.required=true;
    const reward=field(form,'XP thưởng','number',20);
    name.required=true; name.maxLength=150;
    reward.required=true; reward.min='1'; reward.max='100000';
    button(form,'Lưu mẫu',async()=>{
        if(!name.reportValidity() || !defaultTarget.reportValidity() || !reward.reportValidity()) return;
        const wasDisabled=schedule.disabled;
        form.disabled=true; schedule.disabled=true;
        try {
            const item=await api('templates'+(+template.value?'/'+template.value:''),{
                name:name.value,condition:condition.value,reward:+reward.value,target:defaultTarget.valueAsNumber
            },!!+template.value);
            if(view!==viewVersion) return;
            const previous=data.templates.find(t=>t.id===item.id);
            if(previous) Object.assign(previous,item); else data.templates.push(item);
            let option=[...template.options].find(o=>+o.value===item.id);
            if(!option) option=el('option',item.name,template);
            option.value=item.id; option.textContent=item.name; template.value=item.id;
            template.dispatchEvent(new Event('change')); status.textContent='Đã lưu mẫu nhiệm vụ.';
        } catch(error) {
            schedule.disabled=wasDisabled;
            throw error;
        } finally { form.disabled=false; }
    });
    el('h3','Giao nhiệm vụ theo ngày',box).className='h6';
    const date=field(box,'Ngày áp dụng','date',new Intl.DateTimeFormat('en-CA',{timeZone:'Asia/Ho_Chi_Minh'}).format(new Date()));
    date.min=date.value; date.required=true;
    const target=field(box,'Số lần cần hoàn thành trong ngày','number',1);
    target.min=defaultTarget.min; target.max=defaultTarget.max; target.required=true;
    const schedule=button(box,'Giao mẫu đang chọn cho ngày này',()=>{
        if(date.reportValidity() && target.reportValidity()) return saved('daily',{templateId:+template.value,day:date.value,target:target.valueAsNumber});
    });
    schedule.disabled=!+template.value;
    for(const input of [name,condition,defaultTarget,reward]) input.addEventListener('input',()=>{
        schedule.disabled=true;
        status.textContent='Lưu mẫu trước khi giao nhiệm vụ theo ngày.';
    });
    template.onchange=()=>{
        const selected=data.templates.find(t=>t.id===+template.value);
        name.value=selected?.name??'';
        condition.value=selected?.condition??'exam';
        reward.value=selected?.reward??20;
        defaultTarget.value=selected?.target??1;
        target.value=defaultTarget.value;
        schedule.disabled=!selected;
    };
    data.daily.forEach(m=>{el('h3',m.name+' · '+m.day.slice(0,10)+' · Mục tiêu '+m.target+' lần',box).className='h6';m.progress.forEach(p=>el('p',p.student+' · '+p.count+'/'+m.target+(p.claimed?' · Đã nhận':''),box));});
    const levels=panel('Cấp độ'), level=select(levels,'Chọn cấp',[{id:0,name:'Tạo cấp mới'},...data.levels]);
    const levelName=field(levels,'Tên cấp'), threshold=field(levels,'XP tối thiểu','number');
    level.onchange=()=>{const l=data.levels.find(l=>l.id===+level.value);levelName.value=l?.name??'';threshold.value=l?.threshold??0;};
    button(levels,'Lưu cấp độ',()=>saved('levels'+(+level.value?'/'+level.value:''),{name:levelName.value,threshold:+threshold.value},!!+level.value));
}
async function render(view=++viewVersion) {
    roomEvents?.abort();
    clearInterval(timer); root.replaceChildren(); status.textContent=''; setHeading(defaultHeading,defaultTip);
    const [mode,id]=location.hash.slice(1).split('/');
    if(mode==='room' && /^\d+$/.test(id)) return room(id,view);
    if(mode==='result' && /^\d+$/.test(id)) return result(id,view);
    if(page==='assignments') return assignmentList(false,view);
    if(page==='grading') return assignmentsStaff(view);
    if(page==='bank') return bank(view);
    if(page==='admin') {
        const sections=[['settings','Nhiệm vụ & cấp độ'],['bank','Ngân hàng đề'],['grading','Bài tập'],['history','Bài làm']];
        const active=sections.some(([key])=>key===mode)?mode:'settings';
        const nav=el('nav',null,root);nav.className='task-switch';nav.setAttribute('aria-label','Quản lý học tập');
        sections.forEach(([key,label])=>{const a=el('a',label,nav);a.href='#'+key;if(key===active)a.setAttribute('aria-current','page');});
        if(active==='settings') return settings(view);if(active==='bank')return bank(view);if(active==='grading')return assignmentsStaff(view);return historyList(new Map(),null,view);
    }
    if(page==='missions') {
        const data=await api('me/missions');
        if(view!==viewVersion) return;
        const box=panel(data.xp+' XP · '+(data.level??'Chưa có cấp'));
        if(!data.missions.length) el('p','Chưa có nhiệm vụ.',box);
        data.missions.forEach(m=>{
            const entry=el('article',null,box);entry.className='review-answer';el('h3',m.name,entry).className='h6';
            const progress=el('progress',null,entry);progress.max=m.target;progress.value=m.count;progress.setAttribute('aria-label',m.name);
            el('p',m.count+'/'+m.target+' lần hoàn thành · Thưởng '+m.reward+' XP · '+m.day.slice(0,10),entry);
            if(m.claimed) el('span','Đã nhận thưởng',entry).className='study-state correct';
            else if(m.count>=m.target) button(entry,'Nhận XP',()=>saved('me/missions/'+m.id+'/claim',{})).classList.add('primary');
            else el('span',m.pastDay?'Đã hết ngày thực hiện':'Còn '+(m.target-m.count)+' lần để nhận XP',entry).className='study-state skipped';
        });
        return;
    }
    const [exams,recent]=await Promise.all([api('exams'),api('attempts')]);
    if(view!==viewVersion) return;
    const box=panel('Đề luyện tập');
    if(!exams.length) {
        el('p','Chưa có đề luyện tập được xuất bản.',box);
        const tasks=el('a','Xem bài tập được giao',box);
        tasks.href='/Student/Assignments';tasks.className='study-action';
    }
    for(const exam of exams) {
        const line=el('article',null,box);line.className='study-row';
        const info=el('div',null,line);el('h3',exam.title,info);
        el('p',exam.items.length+' câu hỏi · '+exam.minutes+' phút · Thang điểm '+exam.maxScore,info).className='study-meta';
        button(line,'Vào làm bài',()=>start(exam.id)).classList.add('primary');
    }
    const help=el('details',null,box);help.className='study-help';el('summary','Lần đầu luyện thi?',help);
    el('p','Chọn “Vào làm bài” để bắt đầu tính giờ hoặc mở lại lượt luyện còn hạn. Chọn đáp án rồi bấm “Nộp bài thi” để xem điểm.',help);
    await historyList(new Map(exams.map(e=>[e.id,e.title])),recent,view);
}
function refresh() {
    const view=++viewVersion;
    render(view).catch(e=>{
        if(view!==viewVersion) return;
        status.textContent=e.message;
        button(status,'Thử tải lại',refresh);
    });
}
window.addEventListener('hashchange',refresh);
refresh();
