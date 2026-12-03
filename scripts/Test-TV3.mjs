// Run from the repository root after dotnet build. Uses isolated loopback hosts.
import {spawn} from 'node:child_process';
import {randomUUID} from 'node:crypto';
import assert from 'node:assert/strict';
import {setTimeout as wait} from 'node:timers/promises';
import {resolve} from 'node:path';

const salt=randomUUID().replaceAll('-','');
const password='Tv3!'+salt, adminEmail='admin@donet.academy';
const sql=process.argv.includes('--sql');
const configuration=process.argv.includes('--release')?'Release':'Debug';
const env={...process.env, ASPNETCORE_ENVIRONMENT:'Development',DatabaseProvider__Mode:sql?'SqlServer':'InMemoryDemo',
    Tv1__SeedDemo:'true', Tv1__CreateSchema:'true', Tv1__AdminEmail:adminEmail,Tv1__AdminPassword:password,
    Tv1__DemoPassword:password,Backend__BaseUrl:'http://127.0.0.1:5149/'};
if(sql) env.ConnectionStrings__DefaultConnection='Server=(localdb)\\MSSQLLocalDB;Database=TV3_Test_'+salt+';Integrated Security=true;TrustServerCertificate=true';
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
    for(let i=0;i<100;i++) {
        if(child.exitCode!==null) throw Error('Host exited: '+child.exitCode);
        if(await fetch(url).then(r=>r.ok).catch(()=>false)) return;
        await wait(300);
    }
    throw Error('Host unavailable: '+url);
}
async function call(token,path,body,method=body===undefined?'GET':'POST',status=200) {
    const res=await fetch('http://127.0.0.1:5149/api/'+path,{method,headers:{'Content-Type':'application/json',
        ...(token?{Authorization:'Bearer '+token}:{})},body:body===undefined?undefined:JSON.stringify(body)});
    const text=await res.text();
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
        soDienThoai:'0901234568',maMonHoc:subjectId,bangCapChungChi:'Chứng chỉ',urlHoSo:'https://example.test/cv.pdf'},'POST',201);
    const secondTeacher=await login(teacherEmail,'GiaoVien');
    const secondProfile=await call(secondTeacher,'auth/me');
    await call(admin,'admin/teachers/'+secondProfile.maHoSoGiaoVien+'/review',{approve:true},'PUT',204);
    const otherEmail='tv3-'+salt+'@example.test';
    await call(null,'auth/register',{role:'HocSinh',email:otherEmail,password,confirmPassword:password,hoTen:'HS kiểm thử',
        soDienThoai:'0900000001',maKhoiLop:opts.grades[0].id,maToHopMon:opts.combinations[0].id},'POST',201);
    const student=await login(otherEmail,'HocSinh'), other=demoStudent;
    const me=await call(student,'auth/me');
    const api=(user,p,...args)=>call(user,'tv3/'+p,...args);
    const warmup=await api(admin,'templates',{name:'Nộp bài khởi động',condition:'assignment',reward:90});
    const today=new Date(Date.now()+7*3600000).toISOString().slice(0,10);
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
    const {id:exam}=await api(teacher,'exams',{subjectId,title:'Đề kiểm thử',minutes:10,maxScore:10,
        items:ids.map((questionId,i)=>({questionId,weight:[4,3,3][i]}))});
    assert(!(await api(student,'exams')).some(x=>x.id===exam));
    await api(teacher,'exams/'+exam+'/publish',{});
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
        await api(teacher,'submissions/'+submission.id+'/grade',{score:8,comment:'Đạt',revision:0},'PUT');
        await api(secondTeacher,'submissions/'+submission.id+'/grade',{score:1,comment:'Khác GV',revision:1},'PUT',404);
        await api(teacher,'submissions/'+submission.id+'/grade',{score:1,comment:'Tab cũ',revision:0},'PUT',409);
        const graded=(await api(student,'assignments')).find(x=>x.id===task.id).submissions[0];assert.equal(graded.score,8);
    }
    assert.equal(await progressCount(student),2);
    assert.equal(await progressCount(other),1);
    const draftTask={subjectId,students:[me.maHoSoHocSinh],examId:exam,title:'Kiểm tra hạn nộp',instructions:'Làm bài đúng hạn',
        due:new Date(Date.now()+60000)};
    const timed=await api(teacher,'assignments',draftTask);
    await api(teacher,'assignments/'+timed.id,{...draftTask,due:new Date(Date.now()+3000)},'PUT');
    const timedAttempt=await start({assignmentId:timed.id});
    await api(teacher,'assignments/'+timed.id,draftTask,'PUT',409);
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
    const extra=await api(teacher,'questions',{subjectId,text:'Câu có hình',explanation:'Lời giải',difficulty:4,
        image:'https://example.test/figure.png',options:['a','b','c','d'],correct:1});
    const created=(await api(teacher,'questions')).find(q=>q.id===extra.id);
    assert.equal(created.difficulty,4);assert.equal(created.image,'https://example.test/figure.png');
    await api(secondTeacher,'questions/'+extra.id+'/archive',{},'POST',403);
    await api(teacher,'questions/'+extra.id+'/archive',{});
    assert(!(await api(teacher,'questions')).some(q=>q.id===extra.id));
    await api(teacher,'questions/'+ids[0]+'/archive',{});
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
    const startPage=await fetch('http://127.0.0.1:5148/tv3/data/exams/'+exam+'/attempts',{
        method:'POST',headers:{cookie:cookies,'Content-Type':'application/json',RequestVerificationToken:pageToken},body:'{}'});
    assert.equal(startPage.status,200); assert((await startPage.json()).id>0);
    const relay=await fetch('http://127.0.0.1:5148/tv3/data/exams',{headers:{cookie:cookies}});
    assert((await relay.json()).some(x=>x.id===exam));
    if(sql) {
        const stopped=new Promise(resolve=>backend.once('exit',resolve));
        backend.kill(); await stopped;
        await ready('http://127.0.0.1:5149/api/profiles/options',host('DONET_Academy.Backend',5149));
        const fresh=await login(otherEmail,'HocSinh');
        assert.equal((await api(fresh,'me/missions')).xp,110);
        assert.equal((await api(fresh,'attempts/'+attempt+'/result')).score,7);
    }
    console.log('PASS: '+(sql?'SQL Server':'InMemory')+', MVC login and exam screen, 7/10, replay, result isolation, both assignment types and grading, XP '+before+' -> '+after.xp);
} catch(error) { for(const h of hosts) console.error(h.lastLog().split('fail:').at(-1).slice(0,2800)); throw error; }
finally { for(const h of hosts) h.kill(); }
