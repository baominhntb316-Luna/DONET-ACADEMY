import assert from 'node:assert/strict';

export async function checkExamTabs(cookies, attempt, base) {
    const {chromium}=await import(process.env.TV3_PLAYWRIGHT_MODULE || 'playwright-core');
    const browser=await chromium.launch({channel:'chrome',headless:true,args:['--no-proxy-server']});
    try {
        const context=await browser.newContext();
        context.setDefaultTimeout(10000);
        context.setDefaultNavigationTimeout(30000);
        await context.addCookies(cookies.split('; ').map(pair=>{
            const index=pair.indexOf('=');
            return {name:pair.slice(0,index),value:pair.slice(index+1),url:base};
        }));
        await context.route('**/*',route=>new URL(route.request().url()).origin===base?route.continue():route.abort());
        const [a,b]=await Promise.all([context.newPage(),context.newPage()]);
        const roomUrl=base+'/Student/Exams#room/'+attempt;
        const apiUrl=base+'/tv3/data/attempts/'+attempt;
        const read=async()=>(await context.request.get(apiUrl)).json();
        const radio=(page,n)=>page.getByRole('radio').nth(n);
        const pick=async(page,n)=>{
            const ack=page.waitForResponse(r=>r.url()===apiUrl+'/choice');
            await radio(page,n).check();
            return (await ack).status();
        };
        const waitSaved=page=>page.getByText('Đã lưu đáp án trên máy chủ.',{exact:true}).waitFor();
        await Promise.all([a,b].map(async page=>{
            await page.goto(roomUrl,{waitUntil:'commit'}); await radio(page,0).waitFor();
        }));
        assert.equal(await pick(a,0),200);
        assert.equal(await pick(b,1),409);
        await b.getByText(/Câu 1 vừa được sửa ở tab khác/).waitFor();
        assert(await radio(b,0).isChecked());

        // Save locally while disconnected, reload the same tab, then lose the first successful reply.
        await b.route(apiUrl+'/choice',route=>route.abort());
        await radio(b,4).check();
        const retry=b.getByRole('button',{name:'Thử lưu lại'});
        await retry.waitFor();
        assert.equal((await read()).draft.length,1);
        const failedSave=b.waitForEvent('requestfailed',r=>r.url()===apiUrl+'/choice');
        await b.getByRole('button',{name:'Nộp bài thi'}).click();
        await failedSave;
        assert.equal((await read()).submitted,false);
        await b.reload({waitUntil:'commit'}); await retry.waitFor();
        assert(await radio(b,4).isChecked());
        await b.unroute(apiUrl+'/choice');
        await b.route(apiUrl+'/choice',async route=>{
            const received=await route.fetch(); assert.equal(received.status(),200); await route.abort();
        },{times:1});
        const lost=b.waitForEvent('requestfailed',r=>r.url()===apiUrl+'/choice');
        await retry.click(); await lost;
        assert.equal((await read()).draft.length,2);
        await retry.click(); await waitSaved(b);

        // A quick second selection must wait for the first write and use its acknowledged value.
        let allowReply;
        const held=new Promise(resolve=>{allowReply=resolve;});
        await b.route(apiUrl+'/choice',async route=>{
            const response=await route.fetch(); await held; await route.fulfill({response});
        },{times:1});
        const firstWrite=b.waitForRequest(r=>r.url()===apiUrl+'/choice');
        await radio(b,5).check(); await firstWrite;
        try { await radio(b,4).check(); } finally { allowReply(); }
        await waitSaved(b);
        const latest=await read();
        const q=latest.questions[1];
        assert.equal(latest.draft.find(a=>a.questionId===q.id).optionId,q.options[0].id);

        // Change a different tab after confirmation but before the submit reaches the server.
        const submit=b.getByRole('button',{name:'Nộp bài thi'});
        await b.route(apiUrl+'/submit',async route=>{
            await pick(a,1); await route.continue();
        },{times:1});
        b.once('dialog',d=>d.accept()); await submit.click();
        await b.getByText(/Hãy kiểm tra lại các câu đã chọn rồi bấm nộp/).waitFor();
        assert.equal((await read()).submitted,false);
        assert(await radio(b,1).isChecked());
        assert.equal(await pick(a,0),200);
        // Timeout while offline must lock all answers and wait for reconnection.
        const c=await context.newPage();
        await c.route(apiUrl,async route=>{
            const res=await route.fetch();
            const json=await res.json();
            json.expires=new Date(Date.parse(json.serverNow)+1200).toISOString();
            await route.fulfill({response:res,json});
        },{times:1});
        await c.goto(roomUrl,{waitUntil:'commit'});
        await radio(c,0).waitFor();
        await c.route(apiUrl+'**',route=>route.abort());
        await c.getByText('Đang chờ kết nối để xác nhận bài nộp.',{exact:true}).first().waitFor();
        assert.equal(await radio(c,0).isDisabled(),true);

        // Server commits the final submit but its response never reaches tab b.
        await b.route(apiUrl+'/submit',async route=>{
            const received=await route.fetch(); assert.equal(received.status(),200); await route.abort();
        },{times:1});
        b.once('dialog',d=>{assert.match(d.message(),/1 câu trống/); return d.accept();});
        await submit.click();
        await b.getByText('7/10 điểm',{exact:true}).waitFor();
        assert.equal((await read()).submitted,true);

        // Once tab c reconnects, it checks the server and navigates straight to the result.
        await c.unroute(apiUrl+'**');
        await c.evaluate(()=>window.dispatchEvent(new Event('online')));
        await c.getByText('7/10 điểm',{exact:true}).waitFor();
        console.log('PASS Chrome two tabs, conflict display, offline reload, lost save and submit replies, change during confirmation, offline timeout lock & recovery, 7/10');
    } finally { await browser.close(); }
}
