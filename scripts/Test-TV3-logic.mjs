import assert from 'node:assert/strict';

export async function checkLogic({api, teacher, student, other, otherId, admin, subjectId, me, today, warmup, warmDay, level, browserLogin}) {
    const missions=()=>api(student,'me/missions');
    const original=(await missions()).missions.find(m=>m.id===warmDay.id);
    await api(admin,'templates/'+warmup.id,{name:'Hỏi AI',condition:'ai',reward:5},'PUT');
    const revised=(await missions()).missions.find(m=>m.id===warmDay.id);
    assert.deepEqual(revised,original);
    assert.equal((await api(admin,'settings')).daily.find(d=>d.id===warmDay.id).name,original.name);
    const templateInput={name:'Mục tiêu của mẫu',condition:'exam',reward:10};
    const {id:templateId}=await api(admin,'templates',{...templateInput,target:3});
    const templatePath='templates/'+templateId;
    const legacy=await api(admin,templatePath,{...templateInput,defaultTarget:3},'PUT');
    assert.equal(legacy.defaultTarget,legacy.target);
    await api(admin,templatePath,{...templateInput,target:4,defaultTarget:3},'PUT',400);
    await api(admin,templatePath,templateInput,'PUT');
    for(const invalid of [0,-1,1.5]) {
        await api(admin,templatePath,{...templateInput,target:invalid},'PUT',400);
        await api(admin,'daily',{templateId,day:today,target:invalid},'POST',400);
    }
    const tomorrow=new Date(Date.parse(today+'T00:00:00Z')+86400000).toISOString().slice(0,10);
    const inherited=await api(admin,'daily',{templateId,day:today});
    const overridden=await api(admin,'daily',{templateId,day:tomorrow,target:5});
    await api(admin,templatePath,{...templateInput,target:7},'PUT');
    const updatedSettings=await api(admin,'settings');
    assert.equal(updatedSettings.templates.find(t=>t.id===warmup.id).target,1);
    assert.equal(updatedSettings.templates.find(t=>t.id===templateId).target,7);
    assert.equal(updatedSettings.daily.find(d=>d.id===inherited.id).target,3);
    assert.equal(updatedSettings.daily.find(d=>d.id===overridden.id).target,5);
    if(browserLogin) await checkTemplateInBrowser(browserLogin);
    const yesterday=new Date(Date.parse(today+'T00:00:00Z')-86400000).toISOString().slice(0,10);
    await api(admin,'daily',{templateId:warmup.id,target:1,day:yesterday},'POST',400);
    await api(admin,'levels/'+level.id,{name:'Cấp kiểm thử',threshold:10000},'PUT');
    assert.notEqual((await missions()).level,'Cấp kiểm thử');
    await api(admin,'levels/'+level.id,{name:'Cấp kiểm thử',threshold:100},'PUT');
    assert.equal((await missions()).level,'Cấp kiểm thử');

    const question={subjectId,text:'2 + 2',explanation:'Cộng hai số',options:['3','4','5','6'],correct:0};
    const q=await api(teacher,'questions',question);
    const readQuestion=async()=>(await api(teacher,'questions')).find(x=>x.id===q.id);
    const first=await readQuestion(), second=await readQuestion();
    await api(teacher,'questions/'+q.id,{...question,correct:1,revision:first.revision},'PUT');
    await api(teacher,'questions/'+q.id,{...question,revision:second.revision,explanation:'Tab cũ'},'PUT',409);
    await api(teacher,'questions/'+q.id,question,'PUT',409);
    const latest=await readQuestion();
    assert.equal(latest.options.find(o=>o.correct).text,'4');
    assert.equal(latest.explanation,question.explanation);
    await api(teacher,'questions/'+q.id,{...question,correct:1,revision:latest.revision,explanation:'Đã đối chiếu'},'PUT');

    const paper={subjectId,title:'Bản A',minutes:10,maxScore:0.01,items:[{questionId:q.id,weight:1}]};
    await api(teacher,'exams',{...paper,maxScore:0.005},'POST',400);
    const exam=await api(teacher,'exams',paper);
    const publish=async()=>Object.assign(exam,await api(teacher,'exams/'+exam.id+'/publish',{revision:exam.revision}));
    const saveExam=async data=>Object.assign(exam,await api(teacher,'exams/'+exam.id,{...data,revision:exam.revision},'PUT'));
    await publish();
    const task={subjectId,students:[me.maHoSoHocSinh],title:'Kiểm thử đổi hạn',instructions:'Trắc nghiệm',
        examId:exam.id,due:new Date(Date.now()+86400000)};
    const firstTask=await api(teacher,'assignments',task);
    const hiddenTask=await api(teacher,'assignments',{...task,title:'Bài giao kiểm thử giao diện'});
    const convertTask=await api(teacher,'assignments',task);
    const updated={...paper,title:'Bản B',maxScore:100};
    await saveExam(updated);
    await publish();
    const reschedule=row=>api(teacher,'assignments/'+row.id,{...task,revision:row.revision,due:new Date(Date.now()+172800000)},'PUT');
    await reschedule(firstTask);
    await saveExam(updated);
    if(browserLogin) {
        await api(student,'exams/'+exam.id+'/attempts',{assignmentId:firstTask.id});
        await rescheduleInBrowser(browserLogin,hiddenTask.id,exam.id);
        const graded=(await api(student,'assignments')).find(a=>a.title==='Khởi động').submissions[0];
        assert.equal(graded.score,7);
        assert.equal(graded.comment,'Đã chấm');
    } else await reschedule(hiddenTask);
    for(const assignmentId of [firstTask.id,hiddenTask.id]) {
        const attempt=await api(student,'exams/'+exam.id+'/attempts',{assignmentId});
        const room=await api(student,'attempts/'+attempt.id);
        assert.equal(room.title,'Bản A');
        const answer={questionId:q.id,optionId:room.questions[0].options[1].id};
        const result=await api(student,'attempts/'+attempt.id+'/submit',{answers:[answer]});
        assert.equal(result.score,paper.maxScore);
    }
    await publish();
    const path='assignments/'+convertTask.id;
    const essay={...task,examId:null};
    await api(teacher,path,essay,'PUT',409);
    const convert=async data=>Object.assign(convertTask,await api(teacher,path,{...data,revision:convertTask.revision},'PUT'));
    await convert({...essay,previousExamId:exam.id});
    const staleTitle='Thay đổi từ tab cũ';
    await api(teacher,path,{...task,title:staleTitle,revision:convertTask.revision,previousExamId:exam.id},'PUT',409);
    await api(teacher,path,{...task,title:staleTitle,revision:convertTask.revision},'PUT',409);
    const visible=async()=>(await api(student,'assignments')).find(row=>row.id===convertTask.id);
    assert.equal((await visible()).examId,null);
    assert.equal((await visible()).title,task.title);
    await convert({...task,previousExamId:null});
    await api(teacher,path,{...essay,title:staleTitle,revision:convertTask.revision,previousExamId:null},'PUT',409);
    // Even if both tabs now request the same type, the stale tab must not update other fields.
    await api(teacher,path,{...task,title:staleTitle,revision:convertTask.revision,previousExamId:null},'PUT',409);
    assert.equal((await visible()).examId,exam.id);
    assert.equal((await visible()).title,task.title);
    await convert({...essay,previousExamId:exam.id});
    await api(student,'assignments/'+convertTask.id+'/submissions',{essay:'Đã chuyển sang tự luận.'});
    await checkQuestionHistory({api,teacher,student,subjectId});
    await checkStaleEditors({api,teacher,other,otherId,paper,task,question});
    console.log('PASS TV3 logic: assigned snapshots, explicit conversion, stale question edits, score precision, mission history, past dates and level changes');
}

async function checkStaleEditors({api,teacher,other,otherId,paper,task,question}) {
    const exam=await api(teacher,'exams',paper);
    const path='exams/'+exam.id;
    const readExam=async()=>(await api(teacher,'exams')).find(x=>x.id===exam.id);
    const original=await readExam();
    const extra=await api(teacher,'questions',{...question,text:'Câu bổ sung cho đề nháp'});
    const updated={...paper,title:'Đề đã bổ sung',items:[...paper.items,{questionId:extra.id,weight:2}]};
    await api(teacher,path,{...updated,revision:original.revision},'PUT');
    await api(teacher,path,{...paper,minutes:25,revision:original.revision},'PUT',409);
    await api(teacher,path,{...paper,minutes:25},'PUT',409);
    await api(teacher,path+'/publish',{revision:original.revision},'POST',409);
    const latest=await readExam();
    assert.equal(latest.published,false);
    assert.equal(latest.title,updated.title);
    assert.equal(latest.minutes,paper.minutes);
    assert.deepEqual(latest.items,updated.items);
    const results=await Promise.all([20,25].map(minutes=>api(teacher,path,
        {...updated,minutes,revision:latest.revision},'PUT',[200,409])));
    assert.deepEqual(results.sort(),[200,409]);

    const essay={...task,examId:null};
    const assignment=await api(teacher,'assignments',essay);
    const taskPath='assignments/'+assignment.id;
    const readTask=async user=>(await api(user,'assignments')).find(x=>x.id===assignment.id);
    const before=await readTask(teacher);
    const expanded={...essay,students:[...essay.students,otherId]};
    await api(teacher,taskPath,{...expanded,revision:before.revision},'PUT');
    assert(await readTask(other));
    const later=new Date(Date.now()+3*86400000);
    await api(teacher,taskPath,{...essay,due:later,revision:before.revision},'PUT',409);
    await api(teacher,taskPath,{...essay,due:later},'PUT',409);
    const current=await readTask(teacher);
    assert.equal(current.due,before.due);
    assert.deepEqual([...current.recipients].sort(),[...expanded.students].sort());
    assert(await readTask(other));
    await api(teacher,taskPath,{...expanded,due:later,revision:current.revision},'PUT');
    assert(await readTask(other));
    console.log('PASS stale exam edits and publish, concurrent saves, assignment visibility and rescheduling after reload');
}

async function checkQuestionHistory({api,teacher,student,subjectId}) {
    const question={subjectId,text:'Lịch sử đổi loại',explanation:'Chọn D',options:['A','B','C','D'],correct:3};
    const binary={...question,kind:'boolean',options:['Đúng','Sai'],correct:0};
    const q=await api(teacher,'questions',question);
    const edit=(data,revision,status=200)=>api(teacher,'questions/'+q.id,{...data,revision},'PUT',status);
    const first=await edit(binary,q.revision);
    const restored=await edit(question,first.revision);
    const draft={subjectId,title:'Giữ đáp án của lượt cũ',minutes:10,maxScore:10,items:[{questionId:q.id,weight:1}]};
    const exam=await api(teacher,'exams',draft);
    const published=await api(teacher,'exams/'+exam.id+'/publish',{revision:exam.revision});
    const changed=await edit({...question,text:'Nội dung mới trong ngân hàng',correct:0},restored.revision);
    const previewPath='exams/'+exam.id+'/published-paper';
    const preview=await api(teacher,previewPath);
    assert.equal(preview.items[0].text,question.text);
    assert.equal(preview.items[0].key,preview.items[0].options[3].id);
    await api(student,previewPath,undefined,'GET',403);
    const attempt=await api(student,'exams/'+exam.id+'/attempts',{});
    const room=await api(student,'attempts/'+attempt.id);
    await api(teacher,'exams/'+exam.id,{...draft,items:[],revision:published.revision},'PUT');
    await api(teacher,previewPath,undefined,'GET',404);
    await edit(binary,changed.revision,409);
    const answers=[{questionId:q.id,optionId:room.questions[0].options[3].id}];
    await api(student,'attempts/'+attempt.id+'/submit',{answers});
    await edit(binary,changed.revision,409);
    assert.equal((await api(student,'attempts/'+attempt.id+'/result')).score,10);
}

async function rescheduleInBrowser({base,password,teacherEmail},taskId,examId) {
    const {chromium}=await import(process.env.TV3_PLAYWRIGHT_MODULE || 'playwright-core');
    const browser=await chromium.launch({channel:'chrome',headless:true,args:['--no-proxy-server']});
    try {
        const context=await browser.newContext();
        await context.route('**/*',r=>new URL(r.request().url()).origin===base?r.continue():r.abort());
        const page=await context.newPage();
        const login=base+'/Account/Login';
        const csrf=(await (await page.request.get(login)).text()).match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];
        const response=await page.request.post(login,{form:{username:'binh.teacher@donet.academy',password,role:'GiaoVien',
            __RequestVerificationToken:csrf},maxRedirects:0});
        assert.equal(response.status(),302);
        await page.goto(base+'/Teacher/Grading',{waitUntil:'commit'});
        const tab=(p,name)=>p.getByRole('tab',{name,exact:true}).click();
        async function selectMath(p) {
            await p.locator('.subject-toolbar').waitFor();
            const picker=p.getByLabel('Chọn môn làm việc');
            if(await picker.count()){
                await picker.selectOption({label:'Toán học'});
                await p.getByRole('button',{name:'Dùng môn này'}).click();
            }
            const locked=p.getByLabel('Môn đang làm việc');
            assert(await locked.isDisabled());
            assert.equal(await locked.inputValue(),'Toán học');
        }
        await selectMath(page);
        await tab(page,'Bài đã giao');
        const started=page.getByRole('article').filter({has:page.getByRole('heading',{name:'Kiểm thử đổi hạn',exact:true})})
            .filter({hasText:'Đã có học sinh bắt đầu làm · Chỉ xem'});
        assert.equal(await started.count(),1);
        assert.equal(await started.getByRole('button',{name:'Sửa bài giao'}).count(),0);
        await tab(page,'Giao bài mới');
        const kind=page.getByLabel('Loại bài',{exact:true});
        assert.equal(await kind.locator('option',{hasText:'Hệ số góc tiếp tuyến'}).count(),1);
        const stale=await context.newPage();
        await stale.goto(page.url());
        await selectMath(stale);
        async function editAssignment(p) {
            await tab(p,'Bài đã giao');
            await p.getByRole('article').filter({has:p.getByRole('heading',{name:'Bài giao kiểm thử giao diện',exact:true})})
                .getByRole('button',{name:'Sửa bài giao'}).click();
        }
        await editAssignment(page);await editAssignment(stale);
        const note='Ghi chú đang nhập ở tab thứ hai';
        await stale.getByRole('tabpanel',{name:'Bài đã giao'}).getByLabel('Hướng dẫn',{exact:true}).fill(note);
        const editPanel=page.getByRole('tabpanel',{name:'Bài đã giao'});
        assert.equal(await editPanel.getByLabel('Loại bài').inputValue(),String(examId));
        await editPanel.getByLabel('Hạn nộp theo giờ địa phương').fill(new Date(Date.now()+3*86400000).toISOString().slice(0,16));
        const saved=page.waitForResponse(r=>r.url().includes('/assignments/'+taskId+'?update=true'));
        await editPanel.getByRole('button',{name:'Lưu chỉnh sửa'}).click();
        assert.equal((await saved).status(),200);
        const stalePanel=stale.getByRole('tabpanel',{name:'Bài đã giao'});
        await stalePanel.getByRole('button',{name:'Lưu chỉnh sửa'}).click();
        await stale.locator('#tv3-status').filter({hasText:'Bài giao đã thay đổi'}).waitFor();
        assert.equal(await stalePanel.getByLabel('Hướng dẫn').inputValue(),note);
        await tab(page,'Chấm bài');
        const grading=page.getByRole('tabpanel',{name:'Chấm bài'}).locator('section')
            .filter({has:page.getByRole('heading',{name:'Khởi động',exact:true})});
        const score=grading.getByLabel('Điểm (0–10)'), comment=grading.getByLabel('Nhận xét');
        await score.fill('7'); await comment.fill('Đã chấm');
        const gradePath='**/submissions/*/grade?update=true';
        let release;
        const pending=new Promise(resolve=>{release=resolve;});
        await page.route(gradePath,async route=>{
            const response=await route.fetch(); await pending; await route.fulfill({response});
        },{times:1});
        try {
            await grading.getByRole('button',{name:'Lưu điểm'}).click();
            assert(await score.isDisabled()); assert(await comment.isDisabled());
        } finally {release();}
        await grading.getByText('Điểm 7/10 · Đã chấm',{exact:true}).waitFor();
        assert(await score.isEnabled()); assert(await comment.isEnabled());
        console.log('PASS started assignment is read-only; grade inputs locked until server confirms');
        await page.goto(base+'/Teacher/ExamBank');
        await selectMath(page);
        assert.equal(await page.getByRole('combobox',{name:'Câu hỏi',exact:true}).count(),0);
        await tab(page,'Ghép đề thi');
        const compose=page.getByRole('tabpanel',{name:'Ghép đề thi'});
        const title='Đề từ giao diện';
        await compose.getByLabel('Tên đề').fill(title);
        await compose.getByRole('checkbox',{name:'2 + 2',exact:true}).check();
        assert.equal(await compose.getByLabel('Trọng số',{exact:true}).first().isVisible(),false);
        await compose.getByLabel('Tìm câu hỏi').fill('Không có câu nào chứa chuỗi này');
        await compose.getByText('Không tìm thấy câu hỏi phù hợp.').waitFor();
        await compose.getByLabel('Tìm câu hỏi').fill('');
        await tab(page,'Tạo câu hỏi');
        const create=page.getByRole('tabpanel',{name:'Tạo câu hỏi'});
        await create.getByLabel('Loại câu hỏi').selectOption('boolean');
        assert.equal(await create.getByLabel('Lựa chọn D').isVisible(),false);
        const body='Câu bổ sung khi đang ghép đề';
        await create.getByLabel('Nội dung câu hỏi').fill(body);
        await create.getByRole('radio',{name:'Sai',exact:true}).check();
        await create.getByLabel('Giải thích').fill('Kiểm tra đáp án.');
        await create.getByRole('button',{name:'Lưu câu hỏi'}).click();
        await page.getByText('Đã lưu câu hỏi.',{exact:true}).waitFor();
        const library=page.getByRole('tabpanel',{name:'Câu hỏi đã tạo'});
        const questionCard=library.getByRole('article').filter({has:page.getByRole('heading',{name:body,exact:true})});
        await questionCard.getByRole('button',{name:'Sửa câu hỏi'}).click();
        assert(await library.getByRole('radio',{name:'Sai',exact:true}).isChecked());
        await library.getByLabel('Giải thích').fill('Đã chỉnh sửa lời giải');
        await library.getByRole('button',{name:'Lưu chỉnh sửa'}).click();
        await questionCard.getByText('Xem đáp án và giải thích').click();
        await questionCard.getByText('Đã chỉnh sửa lời giải').waitFor();
        await tab(page,'Tạo câu hỏi');
        assert.equal(await create.getByLabel('Nội dung câu hỏi').inputValue(),'');
        await tab(page,'Ghép đề thi');
        assert.equal(await compose.getByLabel('Tên đề').inputValue(),title);
        assert(await compose.getByRole('checkbox',{name:'2 + 2',exact:true}).isChecked());
        assert(await compose.getByRole('checkbox',{name:body,exact:true}).isVisible());
        await compose.getByRole('button',{name:'Lưu đề nháp'}).click();
        await page.getByText('Đã lưu đề nháp.',{exact:true}).waitFor();
        const examCard=p=>p.getByRole('article').filter({has:p.getByRole('heading',{name:title,exact:true})});
        await examCard(page).getByText('Xem nội dung đề').click();
        await examCard(page).getByText('2 + 2 · Trọng số 1').waitFor();
        await stale.goto(page.url());
        await tab(stale,'Đề đã tạo');
        await examCard(stale).getByRole('button',{name:'Sửa đề'}).click();
        const staleExam=stale.getByRole('tabpanel',{name:'Đề đã tạo'});
        await staleExam.getByLabel('Tên đề').fill('Tên đang nhập ở tab cũ');
        await examCard(page).getByRole('button',{name:'Sửa đề'}).click();
        const libraryExam=page.getByRole('tabpanel',{name:'Đề đã tạo'});
        await libraryExam.getByLabel('Số phút').fill('30');
        await libraryExam.getByRole('button',{name:'Lưu đề nháp'}).click();
        await examCard(page).getByRole('button',{name:'Xuất bản '+title}).click();
        await page.getByText('Đã xuất bản '+title+'.',{exact:true}).waitFor();
        await staleExam.getByRole('button',{name:'Lưu đề nháp'}).click();
        await stale.locator('#tv3-status').filter({hasText:'Đề thi đã thay đổi'}).waitFor();
        assert.equal(await staleExam.getByLabel('Tên đề').inputValue(),'Tên đang nhập ở tab cũ');
        await examCard(page).getByText('Xem nội dung đề').click();
        await examCard(page).getByText('✓ 4',{exact:true}).waitFor();
        await tab(stale,'Câu hỏi đã tạo'); await tab(page,'Câu hỏi đã tạo');
        await questionCard.getByRole('button',{name:'Sửa câu hỏi'}).click();
        await library.getByLabel('Giải thích').fill('Lời giải mới trước khi lưu trữ');
        await library.getByRole('button',{name:'Lưu chỉnh sửa'}).click();
        await page.getByText('Đã lưu câu hỏi.',{exact:true}).waitFor();
        const staleQuestion=stale.getByRole('article').filter({has:stale.getByRole('heading',{name:body,exact:true})});
        stale.once('dialog',dialog=>dialog.accept());
        await staleQuestion.getByRole('button',{name:'Lưu trữ'}).click();
        await stale.locator('#tv3-status').filter({hasText:'Câu hỏi đã thay đổi'}).waitFor();
        assert(await staleQuestion.isVisible());
        page.once('dialog',dialog=>dialog.accept());
        await questionCard.getByRole('button',{name:'Lưu trữ'}).click();
        await page.getByText('Đã lưu trữ câu hỏi.',{exact:true}).waitFor();
        assert.equal(await questionCard.count(),0);
        console.log('PASS stale archive blocked across tabs; archive with current revision succeeds');
        const multi=await browser.newContext();
        await multi.route('**/*',r=>new URL(r.request().url()).origin===base?r.continue():r.abort());
        const p=await multi.newPage();
        const token=(await (await p.request.get(login)).text()).match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];
        const auth=await p.request.post(login,{form:{username:teacherEmail,password,role:'GiaoVien',__RequestVerificationToken:token},maxRedirects:0});
        assert.equal(auth.status(),302);
        await p.goto(base+'/Teacher/ExamBank');
        await p.getByLabel('Chọn môn làm việc').selectOption({label:'Hóa học'});
        await p.getByRole('button',{name:'Dùng môn này'}).click();
        await p.getByLabel('Nội dung câu hỏi').fill('Nháp cho Hóa học');
        await p.getByRole('button',{name:'Đổi môn'}).click();
        await p.getByLabel('Chọn môn làm việc').selectOption({label:'Toán học'});
        p.once('dialog',d=>d.dismiss());
        await p.getByRole('button',{name:'Dùng môn này'}).click();
        assert.equal(await p.getByLabel('Môn đang làm việc').inputValue(),'Hóa học');
        assert.equal(await p.getByLabel('Nội dung câu hỏi').inputValue(),'Nháp cho Hóa học');
        await p.goto(base+'/Teacher/Grading');
        assert.equal(await p.getByLabel('Môn đang làm việc').inputValue(),'Hóa học');
        assert.equal(await p.getByLabel('Loại bài',{exact:true}).locator('option').count(),1);
        await p.setViewportSize({width:390,height:844});
        await p.goto(base+'/Teacher/ExamBank');
        await tab(p,'Ghép đề thi');
        const content=p.locator('#tv3-content');
        assert(await content.evaluate(el=>el.scrollWidth<=el.clientWidth+1),'Teacher tabs overflow on mobile');
        console.log('PASS teacher subject lock, create and edit tabs, question and exam previews, drafts across tabs, multi-subject selection');

    } finally {await browser.close();}
}

async function checkTemplateInBrowser({base,password,adminEmail}) {
    const {chromium}=await import(process.env.TV3_PLAYWRIGHT_MODULE || 'playwright-core');
    const browser=await chromium.launch({channel:'chrome',args:['--no-proxy-server']});
    try {
        const page=await browser.newPage();
        await page.route('**/*',route=>new URL(route.request().url()).origin===base?route.continue():route.abort());
        const login=base+'/Admin/Account/Login';
        const csrf=(await (await page.request.get(login)).text()).match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];
        const response=await page.request.post(login,{form:{username:adminEmail,password,role:'Admin',
            __RequestVerificationToken:csrf},maxRedirects:0});
        assert.equal(response.status(),302);
        await page.goto(base+'/Admin/Academics',{waitUntil:'commit'});
        // Verify switching away from a slow tab discards its stale response.
        let releaseBank;
        const bankHeld=new Promise(resolve=>{releaseBank=resolve;});
        await page.route('**/tv3/data/questions',async route=>{
            const res=await route.fetch(); await bankHeld; await route.fulfill({response:res});
        },{times:1});
        const bankReq=page.waitForRequest('**/tv3/data/questions');
        await page.getByRole('link',{name:'Ngân hàng đề'}).click();
        await bankReq;
        await page.getByRole('link',{name:'Nhiệm vụ & cấp độ'}).click();
        await page.getByRole('heading',{name:'Nhiệm vụ ngày'}).waitFor();
        releaseBank();
        await page.waitForTimeout(250);
        assert.equal(await page.getByRole('heading',{name:'Biên soạn câu hỏi'}).count(),0);
        const template=page.getByLabel('Mẫu nhiệm vụ',{exact:true});
        const defaultTarget=page.getByLabel('Số lần cần hoàn thành mặc định');
        const dailyTarget=page.getByLabel('Số lần cần hoàn thành trong ngày');
        const name='Kiểm thử mục tiêu trên giao diện';
        await page.getByLabel('Tên nhiệm vụ').fill(name);
        await defaultTarget.fill('3');
        // Verify template fields are locked while saving.
        let releaseSave;
        const saveHeld=new Promise(resolve=>{releaseSave=resolve;});
        await page.route('**/tv3/data/templates',async route=>{
            const res=await route.fetch(); await saveHeld; await route.fulfill({response:res});
        },{times:1});
        const saveReq=page.waitForRequest('**/tv3/data/templates');
        await page.getByRole('button',{name:'Lưu mẫu',exact:true}).click();
        await saveReq;
        assert.equal(await page.getByLabel('Tên nhiệm vụ').isDisabled(),true);
        releaseSave();
        await page.getByText('Đã lưu mẫu nhiệm vụ.',{exact:true}).waitFor();
        assert.equal(await page.getByLabel('Tên nhiệm vụ').isDisabled(),false);
        await page.reload({waitUntil:'commit'});
        await template.selectOption({label:name});
        assert.equal(await defaultTarget.inputValue(),'3');
        assert.equal(await dailyTarget.inputValue(),'3');
        await dailyTarget.fill('5');
        await page.getByRole('button',{name:'Giao mẫu đang chọn cho ngày này'}).click();
        await page.getByRole('heading',{name:new RegExp(name+'.*Mục tiêu 5 lần')}).waitFor();
        await template.selectOption({label:name});
        assert.equal(await defaultTarget.inputValue(),'3');
        assert.equal(await dailyTarget.inputValue(),'3');
        console.log('PASS admin template reload, daily override and independent default');
    } finally {await browser.close();}
}
