import { layout } from './tv3-layout.js';
import { examDraft } from './tv3-exam-draft.js';
const host = document.querySelector('#tv3');
const root = document.querySelector('#tv3-content');
const status = document.querySelector('#tv3-status');
const page = host.dataset.page;
const setHeading=layout(host,page);
const defaultHeading=host.querySelector('h1').textContent;
const defaultTip=host.querySelector('.study-heading p').textContent;
const token = host.querySelector('input[name="__RequestVerificationToken"]').value;

async function api(path, body, update = false) {
    const url='/tv3/data/'+path+(update?'?update=true':'');
    const options={token,toastOnError:false};
    const result=body===undefined ? await window.DonetApi.get(url,options) : await window.DonetApi.post(url,body,options);
    if(!result.ok || result.data===null) {
        const error=new Error(result.error || 'Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.');
        error.status=result.status; throw error;
    }
    return result.data;
}
function el(tag, text, parent) {
    const node = document.createElement(tag);
    if (text !== null) node.textContent = text;
    parent.append(node);
    return node;
}
function panel(title) {
    const section = el('section', null, root);
    section.className = 'study-panel';
    el('h2',title,section).className = 'h5 mb-3';
    return section;
}
function button(parent, title, action) {
    const btn = el('button', title, parent);
    btn.type = 'button';
    btn.className = 'study-action me-2 my-2';
    btn.onclick = async () => {
        btn.disabled = true;
        try { status.textContent = ''; await action(); }
        catch (err) { status.textContent = err.message; status.scrollIntoView({block:'nearest'}); }
        finally { btn.disabled = false; }
    };
    return btn;
}
function field(parent, label, type='text', initial='') {
    const wrap = el('label',label,parent);
    wrap.className = 'd-block mb-2';
    const input = el(type==='textarea'?'textarea':'input',null,wrap);
    if(type!=='textarea') input.type=type;
    input.className='form-control'; input.value=initial;
    return input;
}
function select(parent,label,items,multiple=false) {
    const wrap=el('label',label,parent); wrap.className='d-block mb-2';
    const node=el('select',null,wrap); node.className='form-select'; node.multiple=multiple;
    node.setAttribute('aria-label',label);
    items.forEach(item=>{ el('option',item.name,node).value=item.id; });
    return node;
}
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
async function assignmentList(staff=false, view=viewVersion, preloaded=null) {
    const rows=preloaded??await api('assignments');
    if(view!==viewVersion) return;
    if(!rows.length) el('p','Chưa có bài tập.',panel('Danh sách bài tập'));
    for(const row of rows) {
        const box=panel(row.title); el('p',row.instructions,box);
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
            el('p',sub.score===null?'Chờ chấm':'Điểm '+sub.score+'/10 · '+sub.comment,box);
            if(staff) {
                const score=field(box,'Điểm (0–10)','number',sub.score??''), comment=field(box,'Nhận xét','textarea',sub.comment??'');
                score.min='0'; score.max='10'; score.step='any';
                button(box,'Lưu điểm',async()=>{
                    if(score.value==='' || !Number.isFinite(+score.value) || +score.value<0 || +score.value>10) {score.focus();throw Error('Nhập điểm từ 0 đến 10.');}
                    try {
                        await saved('submissions/'+sub.id+'/grade',{score:+score.value,comment:comment.value,revision:sub.revision},true);
                    } catch(error) {
                        if(error.status===409) throw Error('Điểm đã được sửa ở phiên khác. Tải lại trang để xem điểm mới trước khi chấm tiếp.');
                        throw error;
                    }
                });
            }
        }
    }
}
async function assignmentsStaff(view=viewVersion) {
    const [subjects,roster,exams,rows]=await Promise.all([api('subjects'),api('roster'),api('exams'),api('assignments')]);
    if(view!==viewVersion) return;
    const box=panel('Giao bài tập');
    const pick=select(box,'Bài giao',[{id:0,name:'Tạo mới'},...rows.map(r=>({id:r.id,name:r.title}))]);
    const title=field(box,'Tiêu đề'), subject=select(box,'Môn học',subjects);
    const teacher=page==='admin'?select(box,'Giáo viên phụ trách',roster.teachers):null;
    const recipients=el('fieldset',null,box);
    el('legend','Người nhận bài',recipients).className='h6';
    const list=el('div',null,recipients);list.className='recipient-list';
    const students=roster.students.map(s=>{
        const label=el('label',null,list), input=el('input',null,label);
        input.type='checkbox';input.value=s.id;label.append(s.name);return input;
    });
    const exam=select(box,'Loại bài',[]);
    function refreshExams(selectedExamId=exam.value, retainedRow=null) {
        const subjectId=+subject.value;
        exam.replaceChildren(new Option('Tự luận văn bản',''));
        for(const e of exams.filter(e=>e.published && e.subjectId===subjectId))
            exam.add(new Option(e.title,e.id));
        const current=selectedExamId==null?'':String(selectedExamId);
        if(current && !Array.from(exam.options).some(o=>o.value===current) && retainedRow?.examId===+current && retainedRow.subjectId===subjectId) {
            const retained=el('option','Giữ đề đã giao #'+current,exam);
            retained.value=current; retained.dataset.assigned='';
        }
        exam.value=Array.from(exam.options).some(o=>o.value===current)?current:'';
    }
    refreshExams('');
    subject.onchange=()=>refreshExams(exam.value,rows.find(x=>x.id===+pick.value));
    const due=field(box,'Hạn nộp theo giờ địa phương','datetime-local'), instructions=field(box,'Hướng dẫn','textarea');
    pick.onchange=()=>{
        const row=rows.find(x=>x.id===+pick.value);
        title.value=row?.title??''; instructions.value=row?.instructions??'';
        if(row) {
            subject.value=row.subjectId; if(teacher) teacher.value=row.teacherId;
            const time=new Date(row.due.replace(/Z?$/,'Z'));
            due.value=new Date(time-time.getTimezoneOffset()*60000).toISOString().slice(0,16);
        } else due.value='';
        refreshExams(row?.examId??'',row);
        for(const item of students) item.checked=row?.recipients.includes(+item.value)??false;
    };
    button(box,'Lưu bài giao',()=>{
        if(!title.value.trim()) {title.focus();throw Error('Nhập tiêu đề bài tập.');}
        if(!students.some(s=>s.checked)) {list.querySelector('input')?.focus();throw Error('Chọn ít nhất một người nhận bài.');}
        if(!due.value || new Date(due.value)<=new Date()) {due.focus();throw Error('Chọn hạn nộp trong tương lai.');}
        const original=rows.find(r=>r.id===+pick.value);
        return saved('assignments'+(+pick.value?'/'+pick.value:''),{title:title.value,subjectId:+subject.value,teacherId:teacher?+teacher.value:null,
        students:students.filter(o=>o.checked).map(o=>+o.value),examId:exam.value?+exam.value:null,
        previousExamId:original?.examId??null,revision:original?.revision,
        due:new Date(due.value).toISOString(),instructions:instructions.value},!!+pick.value);
    }).classList.add('primary');
    await assignmentList(true,view,rows);
}
async function bank(view=viewVersion) {
    const [subjects,initialQuestions,exams]=await Promise.all([api('subjects'),api('questions'),api('exams')]);
    if(view!==viewVersion) return;
    let questions=initialQuestions;
    const qbox=panel('Biên soạn câu hỏi');
    qbox.classList.add('author-panel');
    const toolbar=el('div',null,qbox); toolbar.className='subject-toolbar';
    const subject=select(toolbar,'Môn',subjects);
    const firstUsedSubject=subjects.find(s=>questions.some(q=>q.subjectId===s.id));
    if(firstUsedSubject) subject.value=firstUsedSubject.id;
    el('span','Áp dụng cho câu hỏi và đề thi.',toolbar);
    const form=el('fieldset',null,qbox);
    const qsel=select(form,'Câu hỏi',[]);
    const text=field(form,'Nội dung câu hỏi','textarea'); text.rows=3; text.required=true;
    const meta=el('div',null,form); meta.className='author-meta';
    const difficulty=select(meta,'Mức độ',['Nhận biết','Thông hiểu','Vận dụng','Vận dụng cao'].map((name,i)=>({id:i+1,name})));
    difficulty.value=2;
    const kind=select(meta,'Loại câu hỏi',[{id:'choice',name:'Trắc nghiệm bốn lựa chọn'},{id:'boolean',name:'Đúng / Sai'}]);
    const choiceFields=el('div',null,form); choiceFields.className='author-options';
    const opts=['A','B','C','D'].map(c=>field(choiceFields,'Lựa chọn '+c));
    const answerKey=el('fieldset',null,form); answerKey.className='author-key';
    el('legend','Đáp án đúng',answerKey);
    const answerButtons=el('div',null,answerKey);
    const keys=['A','B','C','D'].map((letter,index)=>{
        const label=el('label',null,answerButtons);
        const radio=el('input',null,label); radio.type='radio'; radio.name='question-key'; radio.value=index;
        return {radio,label,caption:el('span',letter,label)};
    });
    const explanation=field(form,'Giải thích','textarea'); explanation.required=true;
    const attachment=el('details',null,form); attachment.className='author-image';
    el('summary','Hình minh họa (tùy chọn)',attachment);
    const image=field(attachment,'Đường dẫn ảnh HTTPS','url');
    function showKind(){
        const binary=kind.value==='boolean';
        choiceFields.hidden=binary;
        keys.forEach(({radio,label,caption},i)=>{
            label.hidden=binary && i>1; radio.disabled=label.hidden;
            caption.textContent=(binary?['Đúng','Sai']:['A','B','C','D'])[i]??'';
        });
        if(!keys.some(k=>k.radio.checked && !k.radio.disabled)) keys[0].radio.checked=true;
    }
    kind.onchange=showKind;
    qsel.onchange=()=>{
        const q=questions.find(x=>x.id===+qsel.value);
        kind.value=q?.kind??'choice'; showKind();
        text.value=q?.text??''; explanation.value=q?.explanation??'';
        difficulty.value=q?.difficulty??2; image.value=q?.image??''; archive.disabled=!q;
        attachment.open=!!q?.image;
        opts.forEach((v,i)=>v.value=q?.options[i]?.text??'');
        keys[Math.min(3,Math.max(0,q?.options.findIndex(o=>o.correct)??0))].radio.checked=true;
        questionDirty=false;
    };
    function refreshQuestionPicker(id=0) {
        qsel.replaceChildren(new Option('Tạo mới','0'));
        for(const q of questions.filter(q=>q.subjectId==null || q.subjectId===+subject.value))
            qsel.add(new Option(q.text,q.id));
        qsel.value=String(id); qsel.onchange();
    }
    async function writeQuestion(path,body,update,archiving=false) {
        subject.disabled=form.disabled=editor.disabled=true;
        try {
            const result=await api(path,body,update);
            questions=await api('questions');
            refreshQuestionPicker(archiving?0:result.id);
            showQuestions(null,new Map(items.map(i=>[i.q.id,{checked:i.include.checked,order:i.order.value,weight:i.weight.value}])));
            if(archiving) publish.hidden=true;
            status.textContent=archiving?'Đã lưu trữ câu hỏi.':'Đã lưu câu hỏi.';
        } finally {subject.disabled=form.disabled=editor.disabled=false;}
    }
    button(form,'Lưu câu hỏi',()=>{
        if(!text.reportValidity() || !explanation.reportValidity()) return;
        const id=+qsel.value;
        return writeQuestion('questions'+(id?'/'+id:''),{subjectId:+subject.value,text:text.value,
            kind:kind.value,options:kind.value==='boolean'?['Đúng','Sai']:opts.map(o=>o.value),
            correct:keys.findIndex(k=>k.radio.checked),explanation:explanation.value,difficulty:+difficulty.value,image:image.value,
            revision:questions.find(q=>q.id===id)?.revision},!!id);
    }).classList.add('primary');
    const archive=button(form,'Lưu trữ câu hỏi',()=>{
        if(confirm('Ngừng dùng câu hỏi này trong đề mới? Các lượt thi cũ vẫn xem được.'))
            return writeQuestion('questions/'+qsel.value+'/archive',{},false,true);
    });
    archive.disabled=true;
    const box=panel('Ghép đề thi');
    box.classList.add('author-panel');
    const courseLabel=el('p','',box); courseLabel.className='exam-subject';
    const editor=el('fieldset',null,box);
    const pick=select(editor,'Đề',[]);
    const title=field(editor,'Tên đề'),numbers=el('div',null,editor); numbers.className='author-meta';
    const minutes=field(numbers,'Số phút','number',45), max=field(numbers,'Điểm tối đa','number',10);
    title.required=true; title.maxLength=200;
    minutes.min='1'; minutes.max='1440'; minutes.required=true;
    max.min='0.01'; max.max='1000'; max.step='0.01'; max.required=true;
    const questionList=el('div',null,editor);
    let items=[];
    function showQuestions(exam,previous=new Map()) {
        questionList.replaceChildren();
        const available=questions.filter(q=>q.subjectId===+subject.value);
        el('p',available.length
            ? 'Tích vào câu muốn đưa vào đề. Bạn có thể đổi thứ tự và trọng số để chia điểm.'
            : 'Môn này chưa có câu hỏi. Bạn có thể thêm câu ở phần Biên soạn câu hỏi phía trên.',questionList);
        items=available.map(q=>{
            const line=el('div',null,questionList); line.className='exam-item';
            const label=el('label',null,line);
            const include=el('input',null,label); include.type='checkbox';
            el('span',q.text,label);
            const index=exam?.items.findIndex(item=>item.questionId===q.id)??-1;
            const entry=previous.get(q.id);
            include.checked=entry?.checked??(index>=0);
            const fields=el('div',null,line); fields.className='exam-item-fields'; fields.hidden=!include.checked;
            const order=field(fields,'Thứ tự','number',entry?.order??(index<0?'':index+1));
            const weight=field(fields,'Trọng số','number',entry?.weight??exam?.items[index]?.weight??1);
            order.required=weight.required=true; order.min='1'; weight.min='0'; weight.max='1000'; weight.step='any';
            include.onchange=()=>{
                fields.hidden=!include.checked;
                order.value=include.checked?1+Math.max(0,...items.map(i=>+i.order.value)):'';
            };
            return {q,include,order,weight};
        });
    }
    function selectExam() {
        const exam=exams.find(e=>e.id===+pick.value);
        title.value=exam?.title??''; examDirty=false;
        minutes.value=exam?.minutes??45; max.value=exam?.maxScore??10;
        showQuestions(exam);
        const unavailable=exam?.items.some(i=>!items.some(item=>item.q.id===i.questionId));
        publish.hidden=!exam || exam.published || !exam.items.length || unavailable;
        publish.textContent=exam?'Xuất bản '+exam.title:'Xuất bản';
        status.textContent=unavailable?'Đề có câu không còn khả dụng. Hãy chọn câu thay thế và lưu lại.':'';
    }
    button(editor,'Lưu đề nháp',async()=>{
        if(!title.reportValidity() || !minutes.reportValidity() || !max.reportValidity()) return;
        const picked=items.filter(i=>i.include.checked).sort((a,b)=>a.order.value-b.order.value);
        for(const item of picked) {
            if(!item.order.reportValidity() || !item.weight.reportValidity()) return;
            if(item.weight.valueAsNumber<=0) {item.weight.focus();throw Error('Trọng số phải lớn hơn 0.');}
        }
        if(new Set(picked.map(i=>+i.order.value)).size!==picked.length || picked.some(i=>!Number.isInteger(+i.order.value) || +i.order.value<=0)) throw Error('Thứ tự phải là số nguyên dương và khác nhau.');
        const draft={title:title.value.trim(),subjectId:+subject.value,minutes:+minutes.value,
            maxScore:+max.value,items:picked.map(i=>({questionId:i.q.id,weight:+i.weight.value}))};
        subject.disabled=form.disabled=editor.disabled=true;
        try {
            const id=+pick.value;
            const revision=exams.find(e=>e.id===id)?.revision;
            const result=await api('exams'+(id?'/'+id:''),{...draft,revision},!!id);
            const updated={...draft,...result,published:false};
            if(id) Object.assign(exams.find(e=>e.id===id),updated);
            else exams.push(updated);
            const option=id?pick.selectedOptions[0]:el('option',updated.title,pick);
            option.textContent=updated.title; option.value=updated.id; pick.value=updated.id;
            selectExam();
            status.textContent='Đã lưu đề nháp.';
        } finally { subject.disabled=form.disabled=editor.disabled=false; }
    });
    const publish=button(editor,'Xuất bản',async()=>{
        const exam=exams.find(e=>e.id===+pick.value);
        subject.disabled=form.disabled=editor.disabled=true;
        try {
            const result=await api('exams/'+exam.id+'/publish',{revision:exam.revision});
            exam.revision=result.revision;
            exam.published=true; selectExam();
            status.textContent='Đã xuất bản '+exam.title+'.';
        } finally { subject.disabled=form.disabled=editor.disabled=false; }
    });
    let questionDirty=false,examDirty=false,activeSubject=subject.value;
    form.addEventListener('input',event=>{if(event.target!==qsel) questionDirty=true;});
    editor.addEventListener('input',event=>{if(event.target!==pick) {publish.hidden=true;examDirty=true;}});
    function loadSubject(){
        activeSubject=subject.value;
        courseLabel.textContent='Môn '+(subject.selectedOptions[0]?.textContent??'');
        refreshQuestionPicker();
        pick.replaceChildren(new Option('Tạo mới','0'));
        for(const e of exams.filter(e=>e.subjectId===+activeSubject)) pick.add(new Option(e.title,e.id));
        selectExam();
    }
    subject.onchange=()=>{
        if((questionDirty || examDirty) && !confirm('Đổi môn và bỏ các thay đổi chưa lưu?')) {subject.value=activeSubject;return;}
        loadSubject();
    };
    pick.onchange=selectExam;
    loadSubject();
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
