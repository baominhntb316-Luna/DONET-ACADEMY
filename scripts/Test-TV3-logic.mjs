import assert from 'node:assert/strict';

export async function checkLogic({api, teacher, student, admin, subjectId, me, today, warmup, warmDay, level, browserLogin}) {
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
    const publish=()=>api(teacher,'exams/'+exam.id+'/publish',{});
    await publish();
    const task={subjectId,students:[me.maHoSoHocSinh],title:'Kiểm thử đổi hạn',instructions:'Trắc nghiệm',
        examId:exam.id,due:new Date(Date.now()+86400000)};
    const firstTask=await api(teacher,'assignments',task);
    const hiddenTask=await api(teacher,'assignments',task);
    const convertTask=await api(teacher,'assignments',task);
    const updated={...paper,title:'Bản B',maxScore:100};
    await api(teacher,'exams/'+exam.id,updated,'PUT');
    await publish();
    const reschedule=id=>api(teacher,'assignments/'+id,{...task,due:new Date(Date.now()+172800000)},'PUT');
    await reschedule(firstTask.id);
    await api(teacher,'exams/'+exam.id,updated,'PUT');
    if(browserLogin) await rescheduleInBrowser(browserLogin,hiddenTask.id,exam.id);
    else await reschedule(hiddenTask.id);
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
    await api(teacher,path,{...essay,previousExamId:exam.id},'PUT');
    const staleTitle='Thay đổi từ tab cũ';
    await api(teacher,path,{...task,title:staleTitle,previousExamId:exam.id},'PUT',409);
    await api(teacher,path,{...task,title:staleTitle},'PUT',409);
    const visible=async()=>(await api(student,'assignments')).find(row=>row.id===convertTask.id);
    assert.equal((await visible()).examId,null);
    assert.equal((await visible()).title,task.title);
    await api(teacher,path,{...task,previousExamId:null},'PUT');
    await api(teacher,path,{...essay,title:staleTitle,previousExamId:null},'PUT',409);
    // Even if both tabs now request the same type, the stale tab must not update other fields.
    await api(teacher,path,{...task,title:staleTitle,previousExamId:null},'PUT',409);
    assert.equal((await visible()).examId,exam.id);
    assert.equal((await visible()).title,task.title);
    await api(teacher,path,{...essay,previousExamId:exam.id},'PUT');
    await api(student,'assignments/'+convertTask.id+'/submissions',{essay:'Đã chuyển sang tự luận.'});
    await checkQuestionHistory({api,teacher,student,subjectId});
    console.log('PASS TV3 logic: assigned snapshots, explicit conversion, stale question edits, score precision, mission history, past dates and level changes');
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
    await api(teacher,'exams/'+exam.id+'/publish',{});
    const attempt=await api(student,'exams/'+exam.id+'/attempts',{});
    const room=await api(student,'attempts/'+attempt.id);
    await api(teacher,'exams/'+exam.id,{...draft,items:[]},'PUT');
    await edit(binary,restored.revision,409);
    const answers=[{questionId:q.id,optionId:room.questions[0].options[3].id}];
    await api(student,'attempts/'+attempt.id+'/submit',{answers});
    await edit(binary,restored.revision,409);
    assert.equal((await api(student,'attempts/'+attempt.id+'/result')).score,10);
}

async function rescheduleInBrowser({base,password},taskId,examId) {
    const {chromium}=await import(process.env.TV3_PLAYWRIGHT_MODULE || 'playwright-core');
    const browser=await chromium.launch({channel:'chrome',headless:true,args:['--no-proxy-server']});
    try {
        const page=await browser.newPage();
        await page.route('**/*',r=>new URL(r.request().url()).origin===base?r.continue():r.abort());
        const login=base+'/Account/Login';
        const csrf=(await (await page.request.get(login)).text()).match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];
        const response=await page.request.post(login,{form:{username:'binh.teacher@donet.academy',password,role:'GiaoVien',
            __RequestVerificationToken:csrf},maxRedirects:0});
        assert.equal(response.status(),302);
        await page.goto(base+'/Teacher/Grading',{waitUntil:'commit'});
        await page.getByLabel('Bài giao',{exact:true}).selectOption(String(taskId));
        assert.equal(await page.getByLabel('Loại bài',{exact:true}).inputValue(),String(examId));
        await page.getByLabel('Hạn nộp theo giờ địa phương').fill(new Date(Date.now()+3*86400000).toISOString().slice(0,16));
        const saved=page.waitForResponse(r=>r.url().includes('/assignments/'+taskId+'?update=true'));
        await page.getByRole('button',{name:'Lưu bài giao'}).click();
        assert.equal((await saved).status(),200);
        await page.goto(base+'/Teacher/ExamBank',{waitUntil:'domcontentloaded'});
        const kind=page.getByLabel('Loại câu hỏi');
        await kind.selectOption('boolean');
        assert.equal(await page.getByLabel(/^Lựa chọn [ABCD]$/).first().isVisible(),false);
        await kind.selectOption('choice');
        assert(await page.getByLabel('Lựa chọn D').isVisible());
        const editor=page.locator('.study-panel').filter({has:page.getByRole('heading',{name:'Ghép đề thi'})});
        await editor.getByLabel('Môn',{exact:true}).selectOption({label:'Hóa học'});
        assert.equal(await editor.getByRole('checkbox',{name:'2 + 2',exact:true}).count(),0);
        await editor.getByLabel('Môn',{exact:true}).selectOption({label:'Toán học'});
        await editor.getByRole('checkbox',{name:'2 + 2',exact:true}).check();
        const title='Đề từ giao diện';
        await editor.getByLabel('Tên đề').fill(title);
        const publish=editor.getByRole('button',{name:/^Xuất bản/});
        assert.equal(await publish.count(),0);
        await editor.getByRole('button',{name:'Lưu đề nháp'}).click();
        await publish.waitFor();
        assert.equal(await publish.textContent(),'Xuất bản '+title);
        await editor.getByLabel('Số phút').fill('30');
        assert.equal(await publish.count(),0);
        await editor.getByRole('button',{name:'Lưu đề nháp'}).click();
        await publish.click();
        await page.getByText('Đã xuất bản '+title+'.',{exact:true}).waitFor();
    } finally {await browser.close();}
}

async function checkTemplateInBrowser({base,password}) {
    const {chromium}=await import(process.env.TV3_PLAYWRIGHT_MODULE || 'playwright-core');
    const browser=await chromium.launch({channel:'chrome',args:['--no-proxy-server']});
    try {
        const page=await browser.newPage();
        await page.route('**/*',route=>new URL(route.request().url()).origin===base?route.continue():route.abort());
        const login=base+'/Admin/Account/Login';
        const csrf=(await (await page.request.get(login)).text()).match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];
        const response=await page.request.post(login,{form:{username:'admin@donet.academy',password,role:'Admin',
            __RequestVerificationToken:csrf},maxRedirects:0});
        assert.equal(response.status(),302);
        await page.goto(base+'/Admin/Academics',{waitUntil:'commit'});
        const template=page.getByLabel('Mẫu nhiệm vụ',{exact:true});
        const defaultTarget=page.getByLabel('Số lần cần hoàn thành mặc định');
        const dailyTarget=page.getByLabel('Số lần cần hoàn thành trong ngày');
        const name='Kiểm thử mục tiêu trên giao diện';
        await page.getByLabel('Tên nhiệm vụ').fill(name);
        await defaultTarget.fill('3');
        await page.getByRole('button',{name:'Lưu mẫu',exact:true}).click();
        await page.getByText('Đã lưu mẫu nhiệm vụ.',{exact:true}).waitFor();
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
