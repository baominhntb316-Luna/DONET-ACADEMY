export const host=document.querySelector('#tv3'), root=document.querySelector('#tv3-content'), status=document.querySelector('#tv3-status');
const token=host.querySelector('input[name="__RequestVerificationToken"]').value;
export async function api(path, body, update = false) {
    const url='/tv3/data/'+path+(update?'?update=true':'');
    const options={token,toastOnError:false};
    const result=body===undefined ? await window.DonetApi.get(url,options) : await window.DonetApi.post(url,body,options);
    if(!result.ok || result.data===null) {
        const error=new Error(result.error || 'Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.');
        error.status=result.status; throw error;
    }
    return result.data;
}
export function el(tag, text, parent) {
    const node = document.createElement(tag);
    if (text !== null) node.textContent = text;
    parent.append(node);
    return node;
}
export function panel(title,parent=root) {
    const section = el('section', null, parent);
    section.className = 'study-panel';
    el('h2',title,section).className = 'h5 mb-3';
    return section;
}
export function button(parent, title, action) {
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
export function field(parent, label, type='text', initial='') {
    const wrap = el('label',label,parent);
    wrap.className = 'd-block mb-2';
    const input = el(type==='textarea'?'textarea':'input',null,wrap);
    if(type!=='textarea') input.type=type;
    input.className='form-control'; input.value=initial;
    return input;
}
export function select(parent,label,items,multiple=false) {
    const wrap=el('label',label,parent); wrap.className='d-block mb-2';
    const node=el('select',null,wrap); node.className='form-select'; node.multiple=multiple;
    node.setAttribute('aria-label',label);
    items.forEach(item=>{ el('option',item.name,node).value=item.id; });
    return node;
}
