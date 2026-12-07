// Run from the repository root after dotnet build. Uses isolated loopback hosts.
import {spawn} from 'node:child_process';
import {randomUUID} from 'node:crypto';
import assert from 'node:assert/strict';
import {setTimeout as wait} from 'node:timers/promises';
import {resolve} from 'node:path';

const salt=randomUUID().replaceAll('-','');
// SĐT phải đúng dạng VN (10 số, đầu 09) và không trùng giữa các tài khoản; họ tên không chứa số.
const phoneBase=parseInt(salt.slice(0,7),16)%90000000;
const phoneFor=n=>'09'+String((phoneBase+n)%100000000).padStart(8,'0');
const letters=n=>String.fromCharCode(65+Math.floor(n/26)%26)+String.fromCharCode(65+n%26);
const password='Tv3!'+salt, adminEmail='bootstrap-'+salt+'@example.test';
const sql=process.argv.includes('--sql');
const postgres=process.argv.includes('--postgres');
const relational=sql || postgres;
const testLearning=process.argv.includes('--tv2-fixture');
const configuration=process.argv.includes('--release')?'Release':'Debug';
const env={...process.env, ASPNETCORE_ENVIRONMENT:'Development',DatabaseProvider__Mode:postgres?'Postgres':sql?'SqlServer':'InMemoryDemo',
    Tv1__SeedDemo:'true', Tv1__CreateSchema:'true', Tv1__AdminEmail:adminEmail,Tv1__AdminPassword:password,
    Tv1__DemoPassword:password,Backend__BaseUrl:'http://127.0.0.1:5149/',
    Tv2__LessonMinStudySeconds:'0'}; // TV2: tắt luật thời gian học tối thiểu khi test tự động bấm hoàn thành bài
if(sql) env.ConnectionStrings__DefaultConnection='Server=(localdb)\\MSSQLLocalDB;Database=TV3_Test_'+salt+';Integrated Security=true;TrustServerCertificate=true';
if (postgres) {
    // Create a fresh database per run on a local disposable PostgreSQL server.
    const url = new URL(process.env.TV3_POSTGRES_URL);
    if (!['postgres:', 'postgresql:'].includes(url.protocol) || !['localhost', '127.0.0.1'].includes(url.hostname))
        throw Error('TV3_POSTGRES_URL must point to a local PostgreSQL test server.');
    url.pathname = '/tv3_test_' + salt;
    env.ConnectionStrings__DefaultConnection = url.toString();
}
if(testLearning) env.Tv2__Gemini__ApiKey='';
const hosts=[];
function host(project,port) {
    const child=spawn('dotnet',[resolve(project,'bin',configuration,'net10.0',project+'.dll'),'--urls','http://127.0.0.1:'+port],
        {cwd:resolve(project),env,windowsHide:true,stdio:['ignore','pipe','pipe']});
    hosts.push(child); let log=''; child.lastLog=()=>log;
    for(const stream of [child.stdout,child.stderr]) stream.on('data',d=>log=(log+d).slice(-12000));
    child.on('exit',code=>{if(code) console.error(log.slice(-4000));});
    return child;
}
async function ready(url,child) {
    // Creating and seeding a fresh LocalDB on CI can take over a minute.
    const deadline=Date.now()+180000;
    while(Date.now()<deadline) {
        if(child.exitCode!==null) throw Error('Host exited: '+child.exitCode);
        if(await fetch(url).then(r=>r.ok).catch(()=>false)) return;
        await wait(300);
    }
    throw Error('Host unavailable: '+url);
}
async function call(token,path,body,method=body===undefined?'GET':'POST',status=200,retryAuth=true) {
    const res=await fetch('http://127.0.0.1:5149/api/'+path,{method,headers:{'Content-Type':'application/json',
        ...(token?{Authorization:'Bearer '+token}:{})},body:body===undefined?undefined:JSON.stringify(body)});
    const text=await res.text();
    if(res.status===429 && retryAuth && process.argv.includes('--class') && ['auth/register','auth/login'].includes(path)) {
        // The existing auth limiter permits 30 requests per minute. Its setup time is excluded from the class measurement.
        await wait(61000);
        return call(token,path,body,method,status,false);
    }
    if(Array.isArray(status)) {
        assert.ok(status.includes(res.status),path+' '+res.status+' '+text.slice(0,300));
        return res.status;
    }
    assert.equal(res.status,status,path+' '+text.slice(0,1300));
    return text && res.headers.get('content-type')?.includes('json') ? JSON.parse(text) : text;
}
try {
    const backend=host('DONET_Academy.Backend',5149),web=host('DONET_Academy.Web',5148);
    await ready('http://127.0.0.1:5149/api/profiles/options',backend);
    await ready('http://127.0.0.1:5148/Account/Login',web);
    const login=async(username,role)=>(await call(null,'auth/login',{username,password,role})).accessToken;
    const admin=await login(adminEmail,'Admin'), teacher=await login('binh.teacher@donet.academy','GiaoVien');
    const demoStudent=await login('an.student@donet.academy','HocSinh');
    const opts=await call(null,'profiles/options');
    const subjectId=opts.subjects.find(x=>x.name==='Toán học').id;
    const teacherEmail='teacher-'+salt+'@example.test';
    await call(null,'auth/register',{role:'GiaoVien',email:teacherEmail,password,confirmPassword:password,hoTen:'GV thứ hai',
        soDienThoai:phoneFor(1),maMonHoc:subjectId,bangCapChungChi:'Chứng chỉ',urlHoSo:'https://example.test/cv.pdf'},'POST',201);
    const secondTeacher=await login(teacherEmail,'GiaoVien');
    const secondProfile=await call(secondTeacher,'auth/me');
    assert.deepEqual(await call(secondTeacher,'tv3/teaching-subjects'),[]);
    const teacherReview = (await call(admin,'admin/teachers')).find(row => row.id === secondProfile.maHoSoGiaoVien);
    const reviewPath = 'admin/teachers/'+secondProfile.maHoSoGiaoVien;
    await call(admin,reviewPath+'/review',{approve:true,version:teacherReview.rowVersion ?? 'initial'},'PUT',204);
    await call(admin,reviewPath+'/subjects/'+subjectId+'/review',{approve:true},'PUT',204);
    const otherEmail='tv3-'+salt+'@example.test';
    await call(null,'auth/register',{role:'HocSinh',email:otherEmail,password,confirmPassword:password,hoTen:'HS kiểm thử',
        soDienThoai:phoneFor(2),maKhoiLop:opts.grades[0].id,maToHopMon:opts.combinations[0].id},'POST',201);
    const student=await login(otherEmail,'HocSinh'), other=demoStudent;
    const me=await call(student,'auth/me');
    const api=(user,p,...args)=>call(user,'tv3/'+p,...args);
    assert.deepEqual((await api(secondTeacher,'teaching-subjects')).map(s=>s.id),[subjectId]);
    const chemistry=opts.subjects.find(s=>s.name==='Hóa học');
    await call(secondTeacher,'profiles/teacher/subjects',{maMonHoc:chemistry.id,trinhDo:'Đại học',giaTienMoiGio:100000},'POST',201);
    assert.deepEqual((await api(secondTeacher,'teaching-subjects')).map(s=>s.id),[subjectId]);
    await call(admin,reviewPath+'/subjects/'+chemistry.id+'/review',{approve:true},'PUT',204);
    assert.deepEqual(new Set((await api(secondTeacher,'teaching-subjects')).map(s=>s.id)),new Set([subjectId,chemistry.id]));
    const warmup=await api(admin,'templates',{name:'Nộp bài khởi động',condition:'assignment',reward:90});
    const today=new Date(Date.now()+7*3600000).toISOString().slice(0,10);
    const tomorrow=new Date(Date.parse(today+'T00:00:00Z')+86400000).toISOString().slice(0,10);
    const samples=(await api(student,'exams')).filter(x=>x.title.startsWith('Luyện nhanh · '));
    assert.equal(samples.length,12);
    assert.equal(new Set(samples.map(x=>x.subjectId)).size,6);
    assert((await api(demoStudent,'assignments')).some(x=>x.title==='Hệ số góc tiếp tuyến'));
    const catalog=await call(student,'academic/courses');
    const courses=catalog.khoaHocs.filter(c=>c.tenKhoaHoc.startsWith('Ôn tập theo chuyên đề · '));
    assert.equal(courses.length,6);
    for(const course of courses) {
        const detail=await call(student,'academic/courses/'+course.maKhoaHoc);
        const lessons=detail.chuongs.flatMap(chapter=>chapter.baiHocs);
        assert.equal(lessons.length,2);
        for(const entry of lessons) {
            const lesson=await call(student,'academic/lessons/'+entry.maBaiHoc);
            assert(lesson.noiDung.includes('Tự luyện:'));
            // TV2 (fix-25): video bài ôn tập là link nhúng YouTube, không còn file MP4 trong wwwroot.
            assert.match(lesson.videoUrl,/^https:\/\/www\.youtube\.com\/embed\/[\w-]{11}$/);
        }
    }
    const binary=await api(teacher,'questions',{subjectId,text:'2 là số chẵn.',explanation:'2 chia hết cho 2.',
        options:['Đúng','Sai'],correct:0,kind:'boolean'});
    const binaryExam=await api(teacher,'exams',{subjectId,title:'Đề đúng/sai',minutes:5,maxScore:10,
        items:[{questionId:binary.id,weight:10}]});
    await api(teacher,'exams/'+binaryExam.id+'/publish',{revision:binaryExam.revision});
    const binaryAttempt=await api(demoStudent,'exams/'+binaryExam.id+'/attempts',{});
    const binaryRoom=await api(demoStudent,'attempts/'+binaryAttempt.id);
    assert.equal(binaryRoom.questions[0].options.length,2);
    const yes=binaryRoom.questions[0].options.find(o=>o.text==='Đúng');
    await api(demoStudent,'attempts/'+binaryAttempt.id+'/submit',{answers:[{questionId:binary.id,optionId:yes.id}]});
    assert.equal((await api(demoStudent,'attempts/'+binaryAttempt.id+'/result')).score,10);
    const settings=await api(admin,'settings');
    assert.deepEqual(settings.conditions.map(c=>c.id).sort(),['ai','assignment','exam','lesson']);
    const learningMissions={};
    for(const condition of ['lesson','ai']) {
        const template={name:'Nhiệm vụ '+condition,condition,reward:9,target:2};
        await api(teacher,'templates',template,'POST',403);
        const created=await api(admin,'templates',template);
        await api(admin,'templates/'+created.id,{...template,condition:'unknown'},'PUT',400);
        learningMissions[condition]=(await api(admin,'daily',{templateId:created.id,day:today})).id;
        const future=await api(admin,'daily',{templateId:created.id,target:1,day:tomorrow});
        assert(!(await api(student,'me/missions')).missions.some(m=>m.id===future.id));
        await api(student,'me/missions/'+learningMissions[condition]+'/claim',{},'POST',409);
    }
    const warmDay=await api(admin,'daily',{templateId:warmup.id,target:1,day:today});
    const warmTask=await api(teacher,'assignments',{subjectId,students:[me.maHoSoHocSinh],title:'Khởi động',instructions:'Viết mục tiêu học tập',due:new Date(Date.now()+3600000)});
    await api(student,'assignments/'+warmTask.id+'/submissions',{essay:'Ôn tập đề Toán.'});
    await api(student,'me/missions/'+warmDay.id+'/claim',{});
    const before=(await api(student,'me/missions')).xp;
    assert.equal(before,90);
    const level=await api(admin,'levels',{name:'Cấp kiểm thử',threshold:before+10});
    const template=await api(admin,'templates',{name:'Hoàn thành một đề',condition:'exam',reward:20});
    const mission=await api(admin,'daily',{templateId:template.id,target:1,day:new Date(Date.now()+7*3600000).toISOString().slice(0,10)});
    const twoExams=await api(admin,'templates',{name:'Hai lượt thi khác nguồn',condition:'exam',reward:5});
    const twoExamMission=await api(admin,'daily',{templateId:twoExams.id,target:2,day:today});
    const ids=[];
    for(let i=1;i<=3;i++) ids.push((await api(teacher,'questions',{subjectId,text:i+' + 2 = ?',explanation:'Cộng thêm hai đơn vị.',
        options:[String(i+2),'0','1','2'],correct:0})).id);
    const {id:exam,revision}=await api(teacher,'exams',{subjectId,title:'Đề kiểm thử',minutes:10,maxScore:10,
        items:ids.map((questionId,i)=>({questionId,weight:[4,3,3][i]}))});
    assert(!(await api(student,'exams')).some(x=>x.id===exam));
    await api(teacher,'exams/'+exam+'/publish',{revision});
    const start=async(body={})=>(await api(student,'exams/'+exam+'/attempts',body)).id;
    const [attempt,replay]=await Promise.all([start(),start()]);assert.equal(attempt,replay);
    const room=await api(student,'attempts/'+attempt);
    assert(!Object.hasOwn(room.questions[0],'key') && !Object.hasOwn(room.questions[0],'explanation'));
    const answers=room.questions.filter((q,i)=>i!==1).map(q=>({questionId:q.id,optionId:q.options[0].id}));
    const submit=(id)=>api(student,'attempts/'+id+'/submit',{answers});
    for(const invalid of [
        [answers[0],answers[0]],
        [{questionId:-1,optionId:answers[0].optionId}],
        [{questionId:answers[0].questionId,optionId:answers[1].optionId}]
    ]) {
        await api(student,'attempts/'+attempt+'/submit',{answers:invalid},'POST',400);
    }
    const otherAttempt=await api(other,'exams/'+exam+'/attempts',{});
    await Promise.all([submit(attempt),submit(attempt),
        api(other,'attempts/'+otherAttempt.id+'/submit',{answers:[]})]);
    const blank=await api(other,'attempts/'+otherAttempt.id+'/result');
    assert.equal(blank.score,0);
    assert(blank.questions.every(q=>q.selected===null && !q.isCorrect));
    const result=await api(student,'attempts/'+attempt+'/result');
    assert.equal(result.score,7);assert.equal(result.correct,2);assert.equal(result.total,3);
    assert.deepEqual(result.questions.map(q=>q.isCorrect),[true,false,true]);
    await api(other,'attempts/'+attempt+'/result',undefined,'GET',404);
    await Promise.all([1,2].map(()=>api(student,'me/missions/'+mission.id+'/claim',{})));
    const after=await api(student,'me/missions');assert.equal(after.xp,before+20);assert.equal(after.level,'Cấp kiểm thử');
    const progressCount=async token=>(await api(token,'me/missions')).missions.find(m=>m.id===twoExamMission.id).count;
    await submit(await start());
    assert.equal(await progressCount(student),1);
    for(const withExam of [true,false]) {
        const task=await api(teacher,'assignments',{subjectId,examId:withExam?exam:null,students:[me.maHoSoHocSinh],
            title:withExam?'Bài có đề':'Bài tự luận',instructions:'Hoàn thành bài tập',due:new Date(Date.now()+3600000)});
        assert(!(await api(other,'assignments')).some(a=>a.id===task.id));
        let content={essay:'Lời giải của học sinh'};
        if(withExam) {
            await api(student,'assignments/'+task.id+'/submissions',{attemptId:attempt},'POST',400);
            const linked=await start({assignmentId:task.id});await submit(linked);content={attemptId:linked};
        }
        const submission=await api(student,'assignments/'+task.id+'/submissions',content);
        if(!withExam) {
            const replay=await api(student,'assignments/'+task.id+'/submissions',{essay:'  '+content.essay+'  '});
            assert.equal(replay.id,submission.id);
            await api(student,'assignments/'+task.id+'/submissions',{essay:'Lời giải khác từ tab thứ hai'},'POST',409);
        }
        await api(teacher,'submissions/'+submission.id+'/grade',{score:8,comment:'Đạt',revision:0},'PUT');
        await api(secondTeacher,'submissions/'+submission.id+'/grade',{score:1,comment:'Khác GV',revision:1},'PUT',404);
        await api(teacher,'submissions/'+submission.id+'/grade',{score:1,comment:'Tab cũ',revision:0},'PUT',409);
        const graded=(await api(student,'assignments')).find(x=>x.id===task.id).submissions[0];assert.equal(graded.score,8);
        if(!withExam) {
            assert.equal(graded.essay,content.essay);
            const scores=[6.5,9];
            const outcomes=await Promise.all(scores.map(score=>api(teacher,'submissions/'+submission.id+'/grade',
                {score,comment:'Điểm '+score,revision:1},'PUT',[200,409])));
            assert.deepEqual([...outcomes].sort(),[200,409]);
            const winner=(await api(student,'assignments')).find(x=>x.id===task.id).submissions[0];
            assert.equal(winner.score,scores[outcomes.indexOf(200)]);
            assert.equal(winner.comment,'Điểm '+winner.score);
            assert.equal(winner.revision,2);
        }
    }
    assert.equal(await progressCount(student),2);
    assert.equal(await progressCount(other),1);
    const draftTask={subjectId,students:[me.maHoSoHocSinh],examId:exam,title:'Kiểm tra hạn nộp',instructions:'Làm bài đúng hạn',
        due:new Date(Date.now()+60000)};
    const timed=await api(teacher,'assignments',draftTask);
    const shortened=await api(teacher,'assignments/'+timed.id,{...draftTask,revision:timed.revision,due:new Date(Date.now()+3000)},'PUT');
    const timedAttempt=await start({assignmentId:timed.id});
    await api(teacher,'assignments/'+timed.id,{...draftTask,revision:shortened.revision},'PUT',409);
    await wait(3100);
    await api(student,'attempts/'+timedAttempt+'/submit',{answers},'POST',409);
    assert((await api(student,'attempts/'+timedAttempt)).expired);
    await api(student,'assignments/'+timed.id+'/submissions',{attemptId:timedAttempt},'POST',409);
    const shortTask=await api(teacher,'assignments',{...draftTask,title:'Đồng bộ trước hạn',due:new Date(Date.now()+5000)});
    const shortAttempt=await start({assignmentId:shortTask.id});
    await api(student,'attempts/'+shortAttempt+'/draft',{answers:answers.slice(0,1)});
    // Leave the room entirely. The server must deliver the saved draft on its own.
    let delivered;
    for(let i=0;i<30;i++) {
        await wait(1000);
        const tasks=await api(teacher,'assignments');
        delivered=tasks.find(t=>t.id===shortTask.id)?.submissions[0];
        if(delivered) break;
    }
    assert.equal(delivered?.attemptId,shortAttempt);
    await api(student,'attempts/'+shortAttempt+'/submit',{answers});
    const closed=await api(student,'attempts/'+shortAttempt+'/result');
    assert.equal(closed.score,4);assert.equal(closed.delivered,true);
    await api(student,'attempts/'+shortAttempt+'/choice',{...answers[1],expectedOptionId:null},'POST',409);

    const concurrent=await start();
    const path='attempts/'+concurrent;
    const [first,second]=room.questions;
    const change=(q,option=0,expectedOptionId=null)=>({questionId:q.id,optionId:q.options[option].id,expectedOptionId});
    const save=(input,status=200)=>api(student,path+'/choice',input,'POST',status);
    await api(other,path+'/choice',change(first),'POST',404);
    await save({...change(first), optionId:second.options[0].id},400);
    assert.deepEqual((await api(student,path)).draft,[]);
    await Promise.all([save(change(first)),save(change(second)),save(change(first))]);
    const confirmed=(await api(student,path)).draft;
    assert.equal(confirmed.length,2);
    await save(change(first,1),409);
    await save(change(first,1,first.options[0].id));
    await api(student,path+'/submit',{answers:[],expectedDraft:confirmed},'POST',409);
    assert.equal((await api(student,path)).submitted,false);
    await api(student,path+'/draft',{answers:[answers[0]]},'POST',409);
    await api(student,path+'/submit',{answers:[answers[0]]},'POST',409);
    await save(change(first,0,first.options[1].id));
    await Promise.all([1,2].map(()=>api(student,path+'/submit',{answers:[],expectedDraft:[...confirmed].reverse()})));
    const study=await call(student,'profiles/study');
    assert.equal(study.streak,1);
    assert.deepEqual(study.days,[today]);
    const concurrentResult=await api(student,path+'/result');
    assert.equal(concurrentResult.score,7);
    assert.deepEqual(concurrentResult.questions.map(q=>q.isCorrect),[true,true,false]);
    await save(change(first,1,first.options[0].id),409);
    const legacyPath='attempts/'+await start();
    await api(student,legacyPath+'/draft',{answers:[answers[0]]});
    await api(student,legacyPath+'/draft',{answers:[]});
    await api(student,legacyPath+'/submit',{answers:[answers[1]]});
    assert.equal((await api(student,legacyPath+'/result')).score,7);
    console.log('PASS concurrent drafts, stale confirmation, conditional update, lost acknowledgement replay, legacy partial submit and closed attempt');
    const extra=await api(teacher,'questions',{subjectId,text:'Câu có hình',explanation:'Lời giải',difficulty:4,
        image:'https://example.test/figure.png',options:['a','b','c','d'],correct:1});
    const created=(await api(teacher,'questions')).find(q=>q.id===extra.id);
    assert.equal(created.difficulty,4);assert.equal(created.image,'https://example.test/figure.png');
    const archive='questions/'+extra.id+'/archive';
    const changedQuestion=await api(teacher,'questions/'+extra.id,{...created,text:'Nội dung mới',revision:created.revision,
        options:created.options.map(o=>o.text),correct:1},'PUT');
    await api(secondTeacher,archive,{revision:changedQuestion.revision},'POST',403);
    await api(teacher,archive,{},'POST',409);
    await api(teacher,archive,{revision:created.revision},'POST',409);
    assert.equal((await api(teacher,'questions')).find(q=>q.id===extra.id).text,'Nội dung mới');
    await api(teacher,archive,{revision:changedQuestion.revision});
    await api(teacher,archive,{revision:changedQuestion.revision});
    assert(!(await api(teacher,'questions')).some(q=>q.id===extra.id));
    const usedQuestion=(await api(teacher,'questions')).find(q=>q.id===ids[0]);
    await api(teacher,'questions/'+usedQuestion.id+'/archive',{revision:usedQuestion.revision});
    assert.equal((await api(student,'attempts/'+attempt+'/result')).score,7);
    const loginPage=await fetch('http://127.0.0.1:5148/Account/Login');
    const cookie=loginPage.headers.getSetCookie().map(c=>c.split(';')[0]).join('; ');
    const csrf=(await loginPage.text()).match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];
    const session=await fetch('http://127.0.0.1:5148/Account/Login',{redirect:'manual',method:'POST',headers:{cookie},
        body:new URLSearchParams({username:otherEmail,password,role:'HocSinh',__RequestVerificationToken:csrf})});
    const cookies=cookie+'; '+session.headers.getSetCookie().map(c=>c.split(';')[0]).join('; ');
    const screen=await fetch('http://127.0.0.1:5148/Student/Exams',{headers:{cookie:cookies}});
    const html=await screen.text();
    assert(html.includes('data-page="exams"'));
    const pageToken=html.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];
    const essayConflict=await fetch('http://127.0.0.1:5148/tv3/data/assignments/'+warmTask.id+'/submissions',{
        method:'POST',headers:{cookie:cookies,'Content-Type':'application/json',RequestVerificationToken:pageToken},
        body:JSON.stringify({essay:'Một nội dung khác'})});
    assert.equal(essayConflict.status,409);
    assert.match((await essayConflict.json()).message,/Nội dung vừa gửi chưa được ghi nhận/);
    const startPage=await fetch('http://127.0.0.1:5148/tv3/data/exams/'+exam+'/attempts',{
        method:'POST',headers:{cookie:cookies,'Content-Type':'application/json',RequestVerificationToken:pageToken},body:'{}'});
    assert.equal(startPage.status,200);
    const browserAttempt=(await startPage.json()).id;
    assert(browserAttempt>0);
    const relay=await fetch('http://127.0.0.1:5148/tv3/data/exams',{headers:{cookie:cookies}});
    assert((await relay.json()).some(x=>x.id===exam));
    if(process.argv.includes('--chrome')) {
        const {checkExamTabs}=await import('./Test-TV3-exam-tabs.mjs');
        await checkExamTabs(cookies,browserAttempt,new URL(screen.url).origin);
    }
    if(process.argv.includes('--class')) {
        const pupils=[];
        // Prepare accounts in small groups, then have all 30 take the same exam together.
        for(let offset=0;offset<30;offset+=5) {
            pupils.push(...await Promise.all(Array.from({length:5},async(_,i)=>{
                const email='class-'+(offset+i)+'-'+salt+'@example.test';
                await call(null,'auth/register',{role:'HocSinh',email,password,confirmPassword:password,hoTen:'HS lớp '+letters(offset+i),
                    soDienThoai:phoneFor(10+offset+i),maKhoiLop:opts.grades[0].id,maToHopMon:opts.combinations[0].id},'POST',201);
                return login(email,'HocSinh');
            })));
        }
        const attempts=await Promise.all(pupils.map(pupil=>api(pupil,'exams/'+exam+'/attempts',{})));
        assert.equal(new Set(attempts.map(a=>a.id)).size,pupils.length);
        const started=performance.now();
        await Promise.all(pupils.map(async(pupil,i)=>{
            const path='attempts/'+attempts[i].id;
            const choices=answers.slice(0,1+i%2);
            await Promise.all(choices.map(c=>api(pupil,path+'/choice',{...c,expectedOptionId:null})));
            const scores=await Promise.all([1,2].map(()=>api(pupil,path+'/submit',{answers:[],expectedDraft:choices})));
            assert(scores.every(result=>result.score===(i%2?7:4)));
            assert.equal((await api(pupil,path+'/result')).correct,choices.length);
        }));
        console.log('PASS class of 30, 45 saved choices, 60 submissions, 30 verified results; write and review phase '+
            ((performance.now()-started)/1000).toFixed(2)+'s');
    }
    const currentMissions=await api(student,'me/missions');
    for(const id of Object.values(learningMissions))
        assert.equal(currentMissions.missions.find(m=>m.id===id).count,0);
    if(testLearning) {
        // TV2: lượt thi tính giờ mở từ trình duyệt (browserAttempt) chưa nộp → AI Tutor khóa, không trừ lượt; nộp xong hỏi lại được.
        const quotaUsed=async()=>(await call(student,'academic/ai-tutor/quota')).soLuotDaDung;
        const usedBefore=await quotaUsed();
        assert.equal((await call(student,'academic/ai-tutor/quota')).dangLamBaiThi,true);
        await call(student,'academic/ai-tutor/ask',{cauHoi:'Đang thi'},'POST',403);
        assert.equal(await quotaUsed(),usedBefore);
        await api(student,'attempts/'+browserAttempt+'/submit',{answers:[]});
        assert.equal((await call(student,'academic/ai-tutor/quota')).dangLamBaiThi,false);
        const {checkLearningMissions,checkOverlappingAi}=await import('./Test-TV3-learning.mjs');
        await checkLearningMissions({call,student,other,missions:learningMissions});
        if(relational) await checkOverlappingAi(call,other,learningMissions.ai);
    }
    const {checkLogic}=await import('./Test-TV3-logic.mjs');
    await checkLogic({api,teacher,student,other,otherId:(await call(other,'auth/me')).maHoSoHocSinh,admin,subjectId,me,today,warmup,warmDay,level,
        browserLogin:process.argv.includes('--chrome')?{base:new URL(screen.url).origin,password,adminEmail,teacherEmail}:null});
    if(relational) {
        const stopped=new Promise(resolve=>backend.once('exit',resolve));
        backend.kill(); await stopped;
        await ready('http://127.0.0.1:5149/api/profiles/options',host('DONET_Academy.Backend',5149));
        const fresh=await login(otherEmail,'HocSinh');
        assert.equal((await api(fresh,'me/missions')).xp,testLearning?128:110);
        assert.equal((await api(fresh,'attempts/'+attempt+'/result')).score,7);
    }
    console.log('PASS: '+(postgres?'PostgreSQL':sql?'SQL Server':'InMemory')+', MVC login and exam screen, 7/10, replay, result isolation, both assignment types and grading, XP '+before+' -> '+after.xp);
} catch(error) { for(const h of hosts) console.error(h.lastLog().split('fail:').at(-1).slice(0,2800)); throw error; }
finally { for(const h of hosts) h.kill(); }
