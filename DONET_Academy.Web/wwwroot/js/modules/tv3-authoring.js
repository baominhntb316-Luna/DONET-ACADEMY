import {api,el,panel,button,field,select,status} from './tv3-controls.js';
import {tabs,entry,trackEditor,mayReplace} from './tv3-workspace.js';

const levels=['Nhận biết','Thông hiểu','Vận dụng','Vận dụng cao'];
const typeName=q=>q.kind==='boolean'?'Đúng / Sai':'Trắc nghiệm';
const matches=(text,query)=>text.toLocaleLowerCase('vi').includes(query.trim().toLocaleLowerCase('vi'));

function questionForm(parent,subjectId,q,onSave) {
    const box=panel(q?'Chỉnh sửa câu hỏi':'Tạo câu hỏi mới',parent);
    const form=el('fieldset',null,box); trackEditor(form);
    const text=field(form,'Nội dung câu hỏi','textarea',q?.text??''); text.required=true; text.rows=3;
    const meta=el('div',null,form); meta.className='author-meta';
    const kind=select(meta,'Loại câu hỏi',[{id:'choice',name:'Trắc nghiệm bốn lựa chọn'},{id:'boolean',name:'Đúng / Sai'}]);
    kind.value=q?.kind??'choice';
    const difficulty=select(meta,'Mức độ',levels.map((name,i)=>({id:i+1,name})));
    difficulty.value=q?.difficulty??2;
    const choices=el('div',null,form); choices.className='author-options';
    const options=['A','B','C','D'].map((letter,i)=>field(choices,'Lựa chọn '+letter,'text',q?.options[i]?.text??''));
    const key=el('fieldset',null,form); key.className='author-key';
    el('legend','Đáp án đúng',key);
    const group=el('div',null,key);
    const radios=options.map((_,i)=>{
        const label=el('label',null,group);
        const radio=el('input',null,label); radio.type='radio'; radio.name=q?'edit-key':'create-key';
        const caption=el('span',null,label);
        radio.checked=q?!!q.options[i]?.correct:i===0;
        return {label,radio,caption};
    });
    function showKind() {
        const binary=kind.value==='boolean'; choices.hidden=binary;
        radios.forEach(({label,radio,caption},i)=>{
            label.hidden=binary && i>=2; radio.disabled=label.hidden;
            caption.textContent=(binary?['Đúng','Sai']:['A','B','C','D'])[i]??'';
            options[i].required=!binary;
        });
        if(!radios.some(x=>x.radio.checked && !x.radio.disabled)) radios[0].radio.checked=true;
    }
    kind.onchange=showKind; showKind();
    const explanation=field(form,'Giải thích','textarea',q?.explanation??''); explanation.required=true;
    const details=el('details',null,form); details.className='author-image';
    el('summary','Hình minh họa (tùy chọn)',details); details.open=!!q?.image;
    const image=field(details,'Đường dẫn ảnh HTTPS','url',q?.image??'');
    button(form,q?'Lưu chỉnh sửa':'Lưu câu hỏi',async()=>{
        const inputs=[text,...(kind.value==='choice'?options:[]),explanation,image];
        if(!inputs.every(input=>input.reportValidity())) return;
        const payload={subjectId,text:text.value.trim(),kind:kind.value,difficulty:+difficulty.value,
            options:kind.value==='boolean'?['Đúng','Sai']:options.map(o=>o.value.trim()),
            correct:radios.findIndex(x=>x.radio.checked),explanation:explanation.value.trim(),image:image.value.trim(),revision:q?.revision};
        form.disabled=true;
        try {
            const result=await api(q?'questions/'+q.id:'questions',payload,!!q);
            onSave({...payload,...result,options:payload.options.map((text,i)=>({text,correct:i===payload.correct}))});
        } finally { form.disabled=false; }
    }).classList.add('primary');
}

function examForm(parent,subjectId,questions,exam,onSave) {
    const box=panel(exam?'Chỉnh sửa đề thi':'Ghép đề thi mới',parent);
    const form=el('fieldset',null,box); trackEditor(form);
    const title=field(form,'Tên đề','text',exam?.title??''); title.maxLength=200; title.required=true;
    const meta=el('div',null,form); meta.className='author-meta';
    const minutes=field(meta,'Số phút','number',exam?.minutes??45), max=field(meta,'Điểm tối đa','number',exam?.maxScore??10);
    minutes.min='1'; minutes.max='1440'; max.min='0.01'; max.max='1000'; max.step='0.01';
    minutes.required=max.required=true;
    el('h3','Chọn câu hỏi từ ngân hàng',form);
    const search=field(form,'Tìm câu hỏi','search');
    const summary=el('p',null,form); summary.className='study-meta'; summary.setAttribute('aria-live','polite');
    const setting=el('label',null,form); setting.className='exam-options';
    const advanced=el('input',null,setting); advanced.type='checkbox';
    setting.append(' Chỉnh thứ tự và trọng số');
    const list=el('div',null,form);
    const empty=el('p','Không tìm thấy câu hỏi phù hợp.',form);
    let inputs=[];
    function filter() {
        for(const item of inputs) item.row.hidden=!matches(item.row.querySelector('label').textContent,search.value);
        empty.hidden=!inputs.length || inputs.some(item=>!item.row.hidden);
    }
    search.oninput=filter;
    function updateSelection() {
        const count=inputs.filter(item=>item.include.checked).length;
        summary.textContent=count?'Đã chọn '+count+' câu':'Chọn các câu theo thứ tự muốn đưa vào đề.';
        for(const item of inputs) item.fields.hidden=!advanced.checked || !item.include.checked;
    }
    advanced.onchange=updateSelection;
    function refresh() {
        const old=new Map(inputs.map(x=>[x.id,x]));
        const available=new Map(questions.filter(q=>q.subjectId===subjectId).map(q=>[q.id,q]));
        for(const item of exam?.items??[]) if(!available.has(item.questionId)) available.set(item.questionId,null);
        for(const [id,x] of old) if(x.include.checked && !available.has(id)) available.set(id,null);
        list.replaceChildren();
        if(!available.size) el('p','Chưa có câu hỏi cho môn này. Mở tab Tạo câu hỏi để thêm câu đầu tiên.',list);
        inputs=Array.from(available,([id,q])=>{
            const previous=old.get(id), index=exam?.items.findIndex(i=>i.questionId===id)??-1;
            const row=el('div',null,list); row.className='exam-item';
            const label=el('label',null,row), include=el('input',null,label);
            include.type='checkbox'; include.checked=previous?.include.checked??(index>=0);
            el('span',q?.text??('Câu #'+id+' đã lưu trữ — bỏ chọn để lưu đề.'),label);
            const fields=el('div',null,row); fields.className='exam-item-fields'; fields.hidden=!include.checked;
            const order=field(fields,'Thứ tự','number',previous?.order.value??(index>=0?index+1:''));
            const weight=field(fields,'Trọng số','number',previous?.weight.value??(index>=0?exam.items[index].weight:1));
            order.min='1'; weight.min='0'; weight.max='1000'; weight.step='any'; order.required=weight.required=true;
            include.onchange=()=>{
                order.value=include.checked?1+Math.max(0,...inputs.map(x=>Number(x.order.value)||0)):'';
                updateSelection();
            };
            return {id,include,order,weight,fields,row,available:!!q};
        });
        updateSelection(); filter();
    }
    refresh();
    button(form,'Lưu đề nháp',async()=>{
        if(![title,minutes,max].every(i=>i.reportValidity())) return;
        const selected=inputs.filter(i=>i.include.checked).sort((a,b)=>+a.order.value-Number(b.order.value));
        if(selected.some(x=>!x.available)) throw Error('Hãy bỏ chọn câu đã lưu trữ trước khi lưu đề.');
        const invalid=selected.flatMap(x=>[x.order,x.weight]).find(i=>!i.validity.valid || i.valueAsNumber<=0);
        if(invalid) {
            advanced.checked=true; updateSelection(); invalid.focus();
            if(invalid.reportValidity()) throw Error('Trọng số phải lớn hơn 0.');
            return;
        }
        if(new Set(selected.map(x=>+x.order.value)).size!==selected.length) {
            advanced.checked=true; updateSelection(); throw Error('Mỗi câu cần một thứ tự khác nhau.');
        }
        const payload={subjectId,title:title.value.trim(),minutes:+minutes.value,maxScore:+max.value,
            items:selected.map(x=>({questionId:x.id,weight:+x.weight.value})),revision:exam?.revision};
        form.disabled=true;
        try {
            const result=await api(exam?'exams/'+exam.id:'exams',payload,!!exam);
            onSave({...payload,...result,published:false});
        } finally {form.disabled=false;}
    }).classList.add('primary');
    return refresh;
}

export function buildBank(parent,subject,questions,exams) {
    const {panes,show}=tabs(parent,{create:'Tạo câu hỏi',questions:'Câu hỏi đã tạo',compose:'Ghép đề thi',exams:'Đề đã tạo'});
    parent.classList.add('author-panel');
    const qEdit=el('div',null,panes.questions), qList=panel('Danh sách câu hỏi',panes.questions);
    const eEdit=el('div',null,panes.exams), eList=panel('Danh sách đề thi',panes.exams);
    const qSearch=field(qList,'Tìm câu đã tạo','search'), eSearch=field(eList,'Tìm đề theo tên','search');
    qSearch.oninput=drawQuestions; eSearch.oninput=drawExams;
    const qRows=el('div',null,qList), eRows=el('div',null,eList);
    let refreshCreate,refreshEdit;
    function resetQuestion(){panes.create.replaceChildren();questionForm(panes.create,subject.id,null,saveQuestion);}
    function resetExam(){panes.compose.replaceChildren();refreshCreate=examForm(panes.compose,subject.id,questions,null,saveExam);}
    function replace(rows,row){
        const i=rows.findIndex(x=>x.id===row.id);
        if(i===-1) rows.unshift(row); else rows[i]=row;
    }
    function saveQuestion(row){
        const editing=questions.some(q=>q.id===row.id);
        replace(questions,row);
        if(editing) qEdit.replaceChildren(); else resetQuestion();
        qSearch.value=''; refreshCreate(); refreshEdit?.(); drawQuestions(); drawExams();
        show('questions'); status.textContent='Đã lưu câu hỏi.';
    }
    function saveExam(row){
        const editing=exams.some(e=>e.id===row.id);
        replace(exams,row);
        if(editing){eEdit.replaceChildren();refreshEdit=null;} else resetExam();
        eSearch.value=''; drawExams(); show('exams'); status.textContent='Đã lưu đề nháp.';
    }
    function drawQuestions(){
        qRows.replaceChildren();
        const rows=questions.filter(q=>(q.subjectId===subject.id || q.subjectId==null) && matches(q.text,qSearch.value));
        if(!rows.length) el('p',qSearch.value?'Không tìm thấy câu hỏi phù hợp.':'Bạn chưa tạo câu hỏi cho môn này.',qRows);
        for(const q of rows){
            const row=entry(qRows,q.text,(q.subjectId==null?'Chưa gán môn · ':'')+typeName(q)+' · '+levels[q.difficulty-1]);
            const details=el('details',null,row); el('summary','Xem đáp án và giải thích',details);
            if(q.image) {const img=el('img',null,details);img.src=q.image;img.alt='Hình minh họa câu hỏi';img.loading='lazy';}
            for(const o of q.options) el('p',(o.correct?'✓ ':'✕ ')+o.text,details).className=o.correct?'answer-correct':'answer-incorrect';
            el('p',q.explanation,details);
            button(row,'Sửa câu hỏi',()=>{
                if(!mayReplace(qEdit)) return;
                qEdit.replaceChildren(); qEdit.dataset.questionId=q.id;
                questionForm(qEdit,subject.id,q,saveQuestion);
                button(qEdit,'Đóng chỉnh sửa',()=>{if(mayReplace(qEdit)) qEdit.replaceChildren();});
                qEdit.querySelector('textarea').focus();
            });
            button(row,'Lưu trữ',async()=>{
                const editingThis=qEdit.childElementCount && Number(qEdit.dataset.questionId)===q.id;
                if((editingThis && !mayReplace(qEdit)) || !confirm('Lưu trữ câu hỏi này? Các lượt thi cũ vẫn xem được.')) return;
                await api('questions/'+q.id+'/archive',{revision:q.revision});
                const index=questions.findIndex(item=>item.id===q.id);
                if(index>=0) questions.splice(index,1);
                if(editingThis) qEdit.replaceChildren();
                refreshCreate(); refreshEdit?.(); drawQuestions(); drawExams(); status.textContent='Đã lưu trữ câu hỏi.';
            });
        }
    }
    function drawExams(){
        eRows.replaceChildren();
        const bank=new Map(questions.map(q=>[q.id,q]));
        const rows=exams.filter(e=>e.subjectId===subject.id && matches(e.title,eSearch.value));
        if(!rows.length) el('p',eSearch.value?'Không tìm thấy đề phù hợp.':'Bạn chưa tạo đề cho môn này.',eRows);
        for(const exam of rows){
            const row=entry(eRows,exam.title,(exam.published?'Đã xuất bản':'Bản nháp')+' · '+exam.items.length+' câu · '+exam.minutes+' phút · '+exam.maxScore+' điểm');
            const details=el('details',null,row); el('summary','Xem nội dung đề',details);
            const preview=el('div',null,details);
            let loaded=false;
            details.ontoggle=async()=>{
                if(!details.open || loaded) return;
                loaded=true;
                try {
                    preview.textContent='Đang tải nội dung đề…';
                    const items=exam.published?(await api('exams/'+exam.id+'/published-paper')).items.map(q=>({
                        ...q,options:q.options.map(o=>({text:o.text,correct:o.id===q.key}))
                    })):exam.items.map(i=>({...bank.get(i.questionId),weight:i.weight}));
                    preview.replaceChildren();
                    if(!items.length) el('p','Đề chưa có câu hỏi.',preview);
                    const list=el('ol',null,preview);
                    for(const q of items) {
                        const li=el('li',null,list);
                        el('strong',(q.text??'Câu đã lưu trữ')+' · Trọng số '+q.weight,li);
                        if(q.image) {const img=el('img',null,li); img.alt='Hình minh họa câu hỏi'; img.src=q.image; img.loading='lazy';}
                        for(const o of q.options??[]) el('p',(o.correct?'✓ ':'✕ ')+o.text,li).className=o.correct?'answer-correct':'answer-incorrect';
                        if(q.explanation) el('p',q.explanation,li);
                    }
                } catch(error) {loaded=false;preview.textContent=error.message+' Đóng rồi mở lại để thử lại.';}
            };
            button(row,'Sửa đề',()=>{
                if(!mayReplace(eEdit)) return;
                eEdit.replaceChildren(); refreshEdit=examForm(eEdit,subject.id,questions,exam,saveExam);
                button(eEdit,'Đóng chỉnh sửa',()=>{if(mayReplace(eEdit)){eEdit.replaceChildren();refreshEdit=null;}});
                eEdit.querySelector('input').focus();
            });
            if(!exam.published && exam.items.length && exam.items.every(i=>bank.has(i.questionId)))
                button(row,'Xuất bản '+exam.title,async()=>{
                    if(eEdit.childElementCount) throw Error('Hoàn tất hoặc đóng chỉnh sửa trước khi xuất bản.');
                    const result=await api('exams/'+exam.id+'/publish',{revision:exam.revision});
                    replace(exams,{...exam,...result,published:true}); drawExams(); status.textContent='Đã xuất bản '+exam.title+'.';
                }).classList.add('primary');
        }
    }
    resetQuestion(); resetExam(); drawQuestions(); drawExams();
}
