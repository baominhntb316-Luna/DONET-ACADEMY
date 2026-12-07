import assert from 'node:assert/strict';
import {setTimeout as wait} from 'node:timers/promises';

// For an isolated TV2 + TV3 build with the local AI generator in scripts/fixtures.
export async function checkLearningMissions({call,student,other,missions}) {
    const read=(user=student)=>call(user,'tv3/me/missions');
    const count=async id=>(await read()).missions.find(m=>m.id===id).count;
    const claim=id=>call(student,'tv3/me/missions/'+id+'/claim',{});
    const initial=(await read()).xp;
    const catalog=await call(student,'academic/courses');
    const course=catalog.khoaHocs.find(c=>c.giaTien===0 && c.soBaiHoc>=2);
    assert.ok(course,'Expected a seeded free course with at least two lessons');
    const coursePath='academic/courses/'+course.maKhoaHoc;
    const detail=await call(student,coursePath);
    const [first,second]=detail.chuongs.flatMap(c=>c.baiHocs);
    const complete=(lesson,status=200)=>call(student,'academic/lessons/'+lesson.maBaiHoc+'/complete',
        {thoiGianHocGiay:30},'POST',status);
    await complete(first,403);
    await call(student,coursePath+'/purchase',{},'POST',201);
    await complete(first);
    await complete(first);
    assert.equal(await count(missions.lesson),1);
    await complete(second);
    assert.equal(await count(missions.lesson),2);
    await Promise.all([claim(missions.lesson),claim(missions.lesson)]);
    assert.equal((await read()).xp,initial+9);

    const ask=cauHoi=>call(student,'academic/ai-tutor/ask',{cauHoi});
    const fallback=await ask('TV3 fixture fallback');
    assert.equal(fallback.laTraLoiDuPhong,true);
    assert.equal(await count(missions.ai),0);
    for(let n=1;n<=2;n++) {
        const answer=await ask('TV3 fixture question '+n);
        assert.equal(answer.traLoi,'TV3 fixture answer');
        assert.equal(answer.laTraLoiDuPhong,false);
        assert.equal(await count(missions.ai),n);
    }
    await Promise.all([claim(missions.ai),claim(missions.ai)]);
    assert.equal((await read()).xp,initial+18);
    const peers=await read(other);
    for(const id of Object.values(missions))
        assert.equal(peers.missions.find(m=>m.id===id).count,0);
    console.log('PASS TV2 to TV3: lesson replay, AI fallback and successes, peer isolation, concurrent claims, XP '+initial+' -> '+(initial+18));
}

export async function checkOverlappingAi(call,student,missionId) {
    const quota=async()=>(await call(student,'academic/ai-tutor/quota')).soLuotDaDung;
    const ask=cauHoi=>call(student,'academic/ai-tutor/ask',{cauHoi});
    const before=await quota();
    const held=ask('TV3 hold fallback');
    try {
        for(let i=0;i<100 && await quota()===before;i++) await wait(50);
        assert.equal(await quota(),before+1);
        assert.equal((await ask('TV3 first successful answer')).laTraLoiDuPhong,false);
    } finally {
        await ask('TV3 release fallback');
        assert.equal((await held).laTraLoiDuPhong,true);
    }
    assert.equal((await ask('TV3 second successful answer')).laTraLoiDuPhong,false);
    assert.equal(await quota(),before+2);
    const progress=await call(student,'tv3/me/missions');
    assert.equal(progress.missions.find(m=>m.id===missionId).count,2,'Two successful AI answers must count twice after a quota refund');
}
