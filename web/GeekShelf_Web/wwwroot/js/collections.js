(() => {
  'use strict';
  const $ = s => document.querySelector(s);
  const room = $('.room');
  if (!room) return;
  const categories = {
    Games: ['Game'], Anime: ['Anime'], Manga: ['Manga'],
    'Movies and TV': ['Movie','TV Show'], Comics: ['Comic','Book'],
    Wishlist: ['Wishlist'], Collectibles: ['Collectible']
  };
  const types = Object.values(categories).flat();
  const key = 'gs-demo-collections-v1';
  const colors = ['#91646d','#357d87','#6e6d9a','#aa7841','#548268','#844c94'];
  const seed = [
    ['Starbound Trails','Game','Adventure, Exploration',4],
    ['Midnight Circuit','Game','Racing, Arcade',5],
    ['Echoes of the Vale','Game','Fantasy, RPG',4],
    ['Pixel Harbor','Game','Simulation',3],
    ['Sky Lanterns','Anime','Fantasy, Adventure',5],
    ['Paper Moon','Manga','Slice of life',4],
    ['The Last Lighthouse','Movie','Mystery',4],
    ['Orbit Station','TV Show','Science fiction',3],
    ['Neon City Chronicles','Comic','Adventure',4]
  ].map(([title,type,genres,rating],i)=>({id:'sample-'+i,title,type,genres,rating,description:'Fictional sample item for the GeekShelf preview.',cover:'',backdrop:'',color:colors[i%colors.length]}));
  let items = [];
  let category = 'Games', page = 0;
  const pageSize = 24, rows = 4, columns = 6;
  const view = $('#collection-view'), itemDialog = $('#item-dialog'), content = $('#item-content');
  const dialog = $('#room-dialog'), oldContent = $('#dialog-content');
  const status = $('#collection-status');
  const screens={home:room,collection:view,wishlist:$('#wishlist-view'),profile:$('#profile-view'),settings:$('#settings-view')};
  const shell=$('#app-shell'),sidebar=$('#sidebar'),toggle=$('#sidebar-toggle');
  let screen='home',gridMode=false;
  let navMode='expanded';
  function notice(s) { (screen==='wishlist'?$('#wishlist-status'):status).textContent=s; }
  const mobile=window.matchMedia('(max-width: 800px)');
  function setNav(mode){
    navMode=mode;
    shell.classList.toggle('nav-closed',mode==='hidden');
    shell.classList.toggle('nav-compact',mode==='compact');
    sidebar.inert=mode==='hidden';
    toggle.setAttribute('aria-expanded',String(mode==='expanded'));
    toggle.setAttribute('aria-label',mode==='expanded'?'Collapse navigation':'Expand navigation');
    $('#focus-mode').setAttribute('aria-pressed',String(mode==='hidden'));
    $('#focus-mode').setAttribute('aria-label',mode==='hidden'?'Show navigation':'Hide navigation');
    $('.focus-label').textContent=mode==='hidden'?'Exit focus':'Focus mode';
  }
  setNav(mobile.matches?'hidden':'expanded');
  mobile.addEventListener('change',e=>setNav(e.matches?'hidden':'expanded'));
  toggle.onclick=()=>setNav(navMode==='expanded'?(mobile.matches?'hidden':'compact'):'expanded');
  $('#focus-mode').onclick=()=>setNav(navMode==='hidden'?'expanded':'hidden');
  $('#nav-close').onclick=$('#nav-shade').onclick=()=>{setNav('hidden');toggle.focus();};
  document.addEventListener('keydown',e=>{if(e.key==='Escape'&&mobile.matches&&navMode!=='hidden'){setNav('hidden');toggle.focus();}});
  function showScreen(name){
    screen=name;Object.entries(screens).forEach(([k,node])=>node.hidden=k!==name);
    const labels={home:'My Room',collection:'My Collection',wishlist:'Wishlist',profile:'Profile',settings:'Settings'};
    $('#screen-title').textContent=labels[name];
    document.querySelectorAll('.nav-buttons [data-nav]').forEach(b=>{if(b.dataset.nav===(name==='collection'?'home':name))b.setAttribute('aria-current','page');else b.removeAttribute('aria-current');});
    if(dialog.open)dialog.close();
    if(mobile.matches)setNav('hidden');
    if(name==='home')renderRoomCounts();
    if(name==='profile')renderProfile();
  }

  try {
    const raw = localStorage.getItem(key);
    if (raw !== null) {
      const parsed=JSON.parse(raw);
      if (!Array.isArray(parsed)) throw new Error('Invalid data');
      items=parsed.filter(x=>!String(x?.id).startsWith('sample-')&&x&&typeof x.title==='string'&&typeof x.id==='string'&&types.includes(x.type));
    }
  } catch { notice('Local collection data is unavailable; showing sample items.'); }
  function save(next) {
    try { localStorage.setItem(key,JSON.stringify(next.filter(i=>!i.cloud))); items=next; return true; }
    catch { return false; }
  }
  function el(tag, text, cls) {
    const node=document.createElement(tag);
    if (text!==undefined) node.textContent=text;
    if (cls) node.className=cls;
    return node;
  }
  function button(label, cb, cls) {
    const node=el('button',label,cls);node.type='button';node.addEventListener('click',cb);return node;
  }
  function safeImage(src) {return typeof src==='string' && /^https:\/\//i.test(src) || typeof src==='string' && /^data:image\/(?:jpeg|png|webp);base64,[a-z0-9+/=]+$/i.test(src);}
  function cover(item) {
    const node=el('div',undefined,'cover-art');
    node.style.setProperty('--cover-color',colors.includes(item.color)?item.color:colors[0]);
    if(safeImage(item.cover)){const img=el('img');img.src=item.cover;img.alt=item.title+' cover';node.append(img);}
    else {node.classList.toggle('cover-placeholder',true);node.append(el('small',item.type,'cover-type'),el('span',item.title,'cover-text'));}
    return node;
  }
  function list() { return items.filter(i=>categories[category].includes(i.type)); }
  function viewItems(){
    const wish=category==='Wishlist';
    const query=$(wish?'#wishlist-search':'#collection-search').value.trim().toLowerCase();
    const sort=$(wish?'#wishlist-sort':'#collection-sort').value;
    const filter=wish?'':$('#collection-filter').value;
    const matches=list().filter(i=>(!filter||(filter==='unset'?!i.status:i.status===filter))&&[i.title,i.genres,i.description].some(v=>String(v||'').toLowerCase().includes(query)));
    if(sort==='title')matches.sort((a,b)=>a.title.localeCompare(b.title));
    if(sort==='rating')matches.sort((a,b)=>(Number(b.rating)||0)-(Number(a.rating)||0));
    if(sort==='newest')matches.sort((a,b)=>String(b.addedAt||'').localeCompare(String(a.addedAt||'')));
    return matches;
  }
  function renderRoomCounts(){
    document.querySelectorAll('.room-part .furniture[data-room-action]').forEach(b=>{
      const types=categories[b.dataset.roomAction],count=b.querySelector('.furniture-count');
      if(!types||!count)return;
      count.textContent=items.filter(i=>types.includes(i.type)).length;
    });
    const total=items.filter(i=>i.type!=='Wishlist').length;
    $('#room-item-count').textContent=total+(total===1?' item':' items');
  }

  // A discounted price shows the old price struck through beside the new one
  function priceLine(item){
    const line=el('small',undefined,'wish-price');
    if(item.discount>0){
      const old=el('s',item.originalPrice),off=el('b','-'+item.discount+'%');
      off.style.cssText='background:#1f7a34;color:#fff;padding:0 6px;border-radius:4px';
      line.append(off,' ',old,' ');
    }
    line.append(el('strong',item.price));return line;
  }

  function render(){
    let platformFilter=$('#platform-filter');
    if(!platformFilter){
      platformFilter=el('select');platformFilter.id='platform-filter';platformFilter.setAttribute('aria-label','Filter by platform');
      for(const [value,label] of [['','All platforms'],['PSN','PlayStation'],['Steam','Steam'],['Xbox','Xbox'],['none','Other']]){const opt=el('option',label);opt.value=value;platformFilter.append(opt);}
      platformFilter.onchange=()=>{page=0;render();};$('#collection-search').after(platformFilter);
    }
    platformFilter.hidden=category!=='Games';
    const wanted=category==='Games'?platformFilter.value:'';
    const matches=viewItems().filter(i=>!wanted||(wanted==='none'?!i.platform:String(i.platform||'').toLowerCase()===wanted.toLowerCase())),pages=Math.max(1,Math.ceil(matches.length/pageSize));
    if(category==='Wishlist'){
      const target=$('#wishlist-list');target.replaceChildren();
      $('#wishlist-total').textContent=matches.length+' / '+list().length+' titles';
      if(!matches.length)target.append(el('div',list().length?'No matching titles.':'Nothing here yet. Add a title to your wishlist.','wish-empty'));
      for(const item of matches){
        const card=button('',()=>details(item.id),'wish-card');
        card.setAttribute('aria-label','View '+item.title);
        const info=el('div',undefined,'wish-info');info.append(el('strong',item.title),el('small',item.genres||'No genres added'),el('small',[item.platform,item.released&&'Released '+item.released].filter(Boolean).join(' · ')),el('small',item.status||'Planned','wish-state'));
        if(item.price)info.append(priceLine(item));
        card.append(cover(item),info,el('span','Details ›','wish-open'));target.append(card);
      }
      return;
    }
    page=Math.max(0,Math.min(page,pages-1));
    $('#collection-title').textContent=category+' Collection';
    $('#collection-count').textContent=matches.length+(matches.length===1?' item':' items')+(matches.length===list().length?'':' of '+list().length)+(matches.length?'':list().length?' · No matching items':' · Add an item to begin');
    $('#collection-select').value=category;
    $('#page-label').textContent=(page+1)+' / '+pages;
    $('#prev-page').disabled=page===0;$('#next-page').disabled=page===pages-1;
    const shelfRows=$('#shelf-rows');shelfRows.classList.toggle('grid-mode',gridMode);shelfRows.replaceChildren();
    const slice=matches.slice(page*pageSize,(page+1)*pageSize);
    for(let r=0;r<rows;r++){
      const row=el('div',undefined,'shelf-row');
      for(const item of slice.slice(r*columns,(r+1)*columns)){
        const b=button('',()=>details(item.id),'shelf-cover');b.setAttribute('aria-label','View '+item.title);b.title=item.title;b.append(cover(item));if(gridMode)b.append(el('span',item.title,'grid-caption'));row.append(b);
      }
      shelfRows.append(row);
    }
  }
  function openCollection(name){
    if(!Object.hasOwn(categories,name))return;
    category=name;page=0;$(name==='Wishlist'?'#wishlist-search':'#collection-search').value='';if(name!=='Wishlist')$('#collection-filter').value='';showScreen(name==='Wishlist'?'wishlist':'collection');
    render();notice('');
    if(name!=='Wishlist')$('#collection-title').focus?.();
  }
  function back(){showScreen('home');}
  function show(title){$('#item-heading').textContent=title;content.replaceChildren();if(!itemDialog.open)itemDialog.showModal();}
  function itemById(id){return items.find(i=>i.id===id);}
  function details(id){
    const item=itemById(id);if(!item)return;
    show('ITEM DETAILS');
    const backdrop=el('div',undefined,'detail-backdrop');
    if(safeImage(item.backdrop)){const img=el('img');img.src=item.backdrop;img.alt=item.title+' backdrop';backdrop.append(img);}
    else backdrop.textContent=item.type;
    const grid=el('div',undefined,'item-detail-grid'),art=el('div',undefined,'detail-cover');art.append(cover(item));
    const info=el('div',undefined,'detail-info');info.append(el('h3',item.title),el('p',[item.type,item.genres].filter(Boolean).join(' · '),'detail-meta'));
    const minutes=Number(item.playtimeMinutes)||0;
    const stats=[item.platform,minutes&&(minutes<60?minutes+' min':Math.round(minutes/60)+' hours')+' played',
      item.achievements&&item.achievements+(item.platform==='PSN'?' trophies':' achievements'),item.lastPlayed&&'Last played '+item.lastPlayed].filter(Boolean).join(' · ');
    if(stats)info.append(el('p',stats,'detail-meta'));
    if(item.type==='Wishlist'&&item.price)info.append(priceLine(item));
    const rating=Math.round(Math.max(0,Math.min(5,Number(item.rating)||0)));
    const stars=el('div','★'.repeat(rating)+'☆'.repeat(5-rating),'detail-rating');stars.setAttribute('aria-label',rating+' out of 5 stars');info.append(stars);
    const state=el('div',undefined,'detail-progress');
    state.append(el('strong',item.status||'Status not set'));
    if(item.progress!==undefined&&item.progress!==null&&item.progress!==''){
      const amount=Math.round(Math.max(0,Math.min(100,Number(item.progress)||0)));
      const bar=el('progress');bar.max=100;bar.value=amount;bar.setAttribute('aria-label','Completion progress');
      state.append(bar,el('span',amount+'% complete'));
    }
    info.append(state);
    if(item.addedAt){const when=new Date(item.addedAt);if(!Number.isNaN(when.getTime()))info.append(el('p','Added '+when.toLocaleDateString(),'detail-meta'));}
    if(item.description)info.append(el('p','Notes','detail-meta'),el('p',item.description,'detail-notes'));
    grid.append(art,info);content.append(backdrop,grid);
    const actions=el('div',undefined,'item-actions');actions.append(button('DELETE ITEM',()=>confirmDelete(id),'danger'),button('EDIT ITEM',()=>editor(id),'accept'));content.append(actions);
  }
  function confirmDelete(id){
    const item=itemById(id);if(!item)return;show('DELETE ITEM');
    content.append(el('p','Remove "'+item.title+'" from your collection?'));
    const error=el('p','');error.setAttribute('role','alert');
    const actions=el('div',undefined,'item-actions');
    actions.append(button('DELETE',async()=>{try{await window.gsCloud.remove(item);}catch(err){error.textContent=err.message;return;}if(!save(items.filter(i=>i.id!==id))){error.textContent='Unable to save this change. Please check browser storage.';return;}itemDialog.close();render();notice('Item deleted.');},'danger'),button('CANCEL',()=>details(id),'cancel'));content.append(error,actions);
  }
  async function imageData(file, maxWidth, maxHeight){
    if(!file||!file.size)return '';
    if(!['image/jpeg','image/png','image/webp'].includes(file.type)||file.size>12*1024*1024)throw new Error('Use a JPG, PNG or WebP image under 12 MB.');
    const bitmap=await createImageBitmap(file);
    try{
      const scale=Math.min(1,maxWidth/bitmap.width,maxHeight/bitmap.height);
      const canvas=document.createElement('canvas');canvas.width=Math.max(1,Math.round(bitmap.width*scale));canvas.height=Math.max(1,Math.round(bitmap.height*scale));
      const ctx=canvas.getContext('2d');ctx.fillStyle='#291f30';ctx.fillRect(0,0,canvas.width,canvas.height);ctx.drawImage(bitmap,0,0,canvas.width,canvas.height);
      return canvas.toDataURL('image/jpeg',.8);
    }finally{bitmap.close();}
  }
  function editor(id){
    const original=id?itemById(id):null;show(original?'EDIT ITEM':'ADD NEW ITEM');
    content.append($('#editor-template').content.cloneNode(true));
    const form=$('#item-form'),f=form.elements;
    for(const type of types){const opt=el('option',type);opt.value=type;f.type.append(opt);}
    f.type.value=original?.type||categories[category][0];f.title.value=original?.title||'';f.genres.value=original?.genres||'';f.description.value=original?.description||'';f.status.value=original?.status||(f.type.value==='Wishlist'?'Planned':'');f.progress.value=original?.progress??'';
    let picked={};
    if(!original){
      const box=el('input'),results=el('div',undefined,'search-results'),message=el('p','');
      box.type='search';box.placeholder='Search by name';box.setAttribute('aria-label','Search by name');message.setAttribute('role','status');
      const search=async()=>{
        const query=box.value.trim();if(!query)return;
        results.replaceChildren();message.textContent='Searching…';
        try{
          const found=await window.gsCloud.search(f.type.value,query);
          message.textContent=found.length?'':'No results.';
          for(const r of found){const choice=button(r.title,()=>{
            const choiceData=picked={externalId:r.externalId,imageUrl:r.imageUrl,backdrop:r.backdrop||r.imageUrl};
              window.gsCloud.details(f.type.value,r.externalId).then(d=>{
                if(picked!==choiceData)return;
                if(d.genres&&!f.genres.value)f.genres.value=d.genres;
                if(d.backdrop)choiceData.backdrop=d.backdrop;
              }).catch(()=>{});
            f.title.value=r.title;f.genres.value=r.genres||(f.type.value==='Comic'?'Comics':'');
            results.replaceChildren();message.textContent='Selected: '+r.title+'. Add your rating and notes, then save.';
              if(r.imageUrl){const art=el('img',undefined,'search-art');art.src=r.imageUrl;art.alt=r.title;results.append(art);}
            });
            const thumb=el(r.imageUrl?'img':'span',r.imageUrl?undefined:'NO IMAGE','search-thumb');
            if(r.imageUrl){thumb.src=r.imageUrl;thumb.alt='';thumb.loading='lazy';}
            choice.prepend(thumb);results.append(choice);}
        }catch(err){message.textContent=err.message;}
      };
      box.onkeydown=e=>{if(e.key==='Enter'){e.preventDefault();search();}};
      f.type.addEventListener('change',()=>{picked={};results.replaceChildren();message.textContent='';});
      const filters=el('div',undefined,'search-filters');
      const mark=()=>{for(const chip of filters.children)chip.setAttribute('aria-pressed',String(chip.dataset.type===f.type.value));};
      for(const [type,label] of [['Game','GAMES'],['Movie','MOVIES'],['TV Show','TV'],['Comic','COMICS'],['Anime','ANIME'],['Manga','MANGA']]){
        const chip=button(label,()=>{
          if(![...f.type.options].some(o=>o.value===type)){const opt=el('option',type);opt.value=type;f.type.append(opt);}
          f.type.value=type;f.type.dispatchEvent(new Event('change',{bubbles:true}));search();
        });
        chip.dataset.type=type;filters.append(chip);
      }
      f.type.addEventListener('change',mark);mark();
      form.prepend(filters,box,button('SEARCH',search),message,results);
    }
    const picker=form.querySelector('.rating-picker');
    function setRating(n){
      f.rating.value=String(n);
      Array.from(picker.children).slice(1).forEach((b,i)=>{
        b.textContent=i<n?'★':'☆';
        b.setAttribute('aria-pressed',String(i+1===n));
      });
    }
    const clear=button('0',()=>setRating(0));clear.setAttribute('aria-label','Clear rating');picker.append(clear);
    for(let i=1;i<=5;i++){const b=button('☆',()=>setRating(i));b.setAttribute('aria-label',i+' star'+(i>1?'s':''));picker.append(b);}
    setRating(Number(original?.rating)||0);
    form.querySelector('.cancel').onclick=()=>original?details(id):itemDialog.close();
    form.addEventListener('submit',async e=>{
      e.preventDefault();
      const error=$('#editor-error'),submit=form.querySelector('[type=submit]');error.textContent='';
      const title=f.title.value.trim();if(!title){error.textContent='Please enter a name.';return;}
      submit.disabled=true;
      try{
        const coverData=await imageData(f.cover.files[0],420,630);
        const backdropData=await imageData(f.backdrop.files[0],850,480);
        if(!form.isConnected||!itemDialog.open)return;
        const item={...original,id:original?.id||('item-'+(globalThis.crypto?.randomUUID?.()||Date.now()+'-'+Math.random().toString(36).slice(2))),title,type:f.type.value,genres:f.genres.value.trim(),rating:Number(f.rating.value),description:f.description.value.trim(),status:f.status.value||(f.type.value==='Wishlist'?'Planned':''),progress:f.progress.value===''?null:Math.round(Math.min(100,Math.max(0,Number(f.progress.value)||0))),addedAt:original?original.addedAt||'':new Date().toISOString(),cover:coverData||original?.cover||'',backdrop:backdropData||original?.backdrop||'',color:original?.color||colors[items.length%colors.length]};
        Object.assign(item,picked);if(backdropData)item.backdrop=backdropData;if(picked.imageUrl&&!coverData)item.cover=picked.imageUrl;
        const stored=await window.gsCloud.save(item,original);item.id=stored.id;
        const next=original?items.map(i=>i.id===id?stored:i):[...items,stored];
        if(!save(next)){error.textContent='Browser storage is full or unavailable. Try smaller images or remove an item.';return;}
        const target=Object.keys(categories).find(c=>categories[c].includes(item.type));openCollection(target);
        const index=viewItems().findIndex(i=>i.id===item.id);page=Math.floor(index/pageSize);render();itemDialog.close();notice(original?'Item updated.':item.type==='Wishlist'?'Item added to your wishlist.':'Item added to your shelf.');
      }catch(err){error.textContent=err.message||'Unable to read image.';}finally{submit.disabled=false;}
    });
  }
  for(const name of Object.keys(categories).filter(n=>n!=='Wishlist')){const opt=el('option',name);opt.value=name;$('#collection-select').append(opt);}
  $('#collection-select').onchange=e=>openCollection(e.target.value);
  ['#collection-search','#wishlist-search'].forEach(q=>$(q).oninput=()=>{page=0;render();});
  ['#collection-sort','#wishlist-sort','#collection-filter'].forEach(q=>$(q).onchange=()=>{page=0;render();});
  $('#collection-grid').onclick=()=>{gridMode=!gridMode;$('#collection-grid').setAttribute('aria-pressed',String(gridMode));$('#collection-grid').textContent=gridMode?'Shelf view':'Grid view';render();};
  $('#prev-page').onclick=()=>{page--;render();};$('#next-page').onclick=()=>{page++;render();};
  $('#collection-back').onclick=back;$('#collection-add').onclick=()=>editor();$('#wishlist-add').onclick=()=>editor();$('#item-dialog .item-close').onclick=()=>itemDialog.close();$('#room-dialog .close').onclick=()=>dialog.close();
  const themes=['Default','Gamer','Otaku','Cinephile'];
  function theme(t){room.dataset.theme=t;try{localStorage.setItem('gs-demo-theme',t);}catch{}$('#theme-name').textContent=t+' theme';$('#theme-select').value=t;$('#room-theme').value=t;}
  let saved;try{saved=localStorage.getItem('gs-demo-theme');}catch{}theme(themes.includes(saved)?saved:'Default');
  $('#theme-select').onchange=$('#room-theme').onchange=e=>theme(e.target.value);
  // Local profile only; no credentials or Firebase data are requested.
  const profileKey='gs-demo-profile-v1', profileDialog=$('#profile-dialog'),profileForm=$('#profile-form');
  const defaultAvatar=$('#profile-avatar').getAttribute('src');
  let profile={name:'Guest',avatar:''};
  try{const obj=JSON.parse(localStorage.getItem(profileKey)||'null');if(obj&&typeof obj.name==='string')profile={name:obj.name.slice(0,40)||'Guest',avatar:safeImage(obj.avatar)?obj.avatar:''};
    else profile.name=sessionStorage.getItem('gs-demo-name')||'Guest';}catch{}
  function renderProfile(){
    $('#room-name').textContent=profile.name+"'s Room";
    $('#nav-name').textContent=profile.name;$('#profile-name').textContent=profile.name;
    $('#nav-avatar').src=profile.avatar||defaultAvatar;$('#profile-avatar').src=profile.avatar||defaultAvatar;
    $('#profile-collection-count').textContent=items.filter(i=>i.type!=='Wishlist').length;
    $('#profile-wishlist-count').textContent=items.filter(i=>i.type==='Wishlist').length;
    const counts=$('#profile-breakdown');counts.replaceChildren();
    const collected=items.filter(i=>i.type!=='Wishlist');
    for(const [name,types] of Object.entries(categories).filter(([n])=>n!=='Wishlist')){
      const count=collected.filter(i=>types.includes(i.type)).length;
      const row=el('div',undefined,'breakdown-row'),bar=el('progress');bar.max=Math.max(1,collected.length);bar.value=count;bar.setAttribute('aria-label',name+' count');
      row.append(el('span',name),bar,el('span',String(count)));counts.append(row);
    }
    const genreCounts=new Map();
    for(const item of collected){for(const genre of new Set(String(item.genres||'').split(',').map(g=>g.trim()).filter(Boolean))){genreCounts.set(genre,(genreCounts.get(genre)||0)+1);}}
    const tags=$('#profile-genres');tags.replaceChildren();
    [...genreCounts].sort((a,b)=>b[1]-a[1]).slice(0,5).forEach(([genre,count])=>tags.append(el('span',genre+' · '+count,'genre-tag')));
    if(!genreCounts.size)tags.append(el('span','No genres added yet.','muted'));

  }
  renderProfile();renderRoomCounts();
  $('#profile-edit').onclick=()=>{profileForm.reset();profileForm.elements.username.value=profile.name;$('#profile-error').textContent='';profileDialog.showModal();};
  $('#profile-close').onclick=$('#profile-cancel').onclick=()=>profileDialog.close();
  profileForm.addEventListener('submit',async e=>{
    e.preventDefault();const f=profileForm.elements,err=$('#profile-error'),submit=profileForm.querySelector('[type=submit]');
    const name=f.username.value.trim();if(!name){err.textContent='Enter a username.';return;}
    submit.disabled=true;err.textContent='';
    try{
      const avatar=f.resetAvatar.checked?'':(await imageData(f.avatar.files[0],320,320)||profile.avatar);
      if(!profileDialog.open)return;
      const next={name,avatar};
      await window.gsSaveProfile(next);profile=next;renderProfile();profileDialog.close();$('#profile-status').textContent='Profile saved.';
    }catch(error){err.textContent=error.message||'Unable to save profile.';}finally{submit.disabled=false;}
  });
  window.addEventListener('gs-items',e=>{
    items=[...items.filter(i=>!i.cloud),...e.detail];renderRoomCounts();renderProfile();
    if(screen==='collection'||screen==='wishlist')render();
  });
  // Imported wishlist games are kept in this browser with the rest of the web wishlist
  window.addEventListener('gs-wishlist',e=>{
    const have=new Set(items.filter(i=>i.type==='Wishlist').map(i=>i.title.toLowerCase()));
    const fresh=(e.detail.add||[]).filter(g=>!have.has(g.title.toLowerCase())).map(g=>({id:g.externalId,type:'Wishlist',title:g.title,cover:g.imageUrl,
      backdrop:g.backdrop||'',description:g.description||'',genres:g.genres||'',platform:'Steam',released:g.released||'',price:g.price||'',originalPrice:g.originalPrice||'',discount:g.discount||0,status:'Planned',rating:0,progress:null,addedAt:new Date().toISOString()}));
    // Give earlier imports their backdrop too
    const art=new Map((e.detail.add||[]).map(g=>[g.externalId,g.backdrop]));
    items=items.map(i=>!i.backdrop&&art.get(i.id)?{...i,backdrop:art.get(i.id)}:i);
    const info=new Map((e.detail.add||[]).map(g=>[g.externalId,g]));
    items=items.map(i=>{const g=info.get(i.id);return g?{...i,platform:'Steam',price:g.price||'',originalPrice:g.originalPrice||'',discount:g.discount||0,released:g.released||'',description:i.description||g.description||'',genres:i.genres||g.genres||''}:i;});
    save([...items.filter(i=>!(e.detail.remove&&String(i.id).startsWith('steam-wish:'))),...fresh]);
    e.detail.added=fresh.length;renderRoomCounts();renderProfile();
    if(screen==='collection'||screen==='wishlist')render();
  });
  window.addEventListener('gs-items-error',e=>notice(e.detail));
  window.addEventListener('gs-user',e=>{profile=e.detail;renderProfile();});
  function logout(){try{sessionStorage.removeItem('gs-demo-name');}catch{}}
  $('#logout').onclick=$('#profile-logout').onclick=logout;
  document.querySelectorAll('[data-nav]').forEach(b=>b.onclick=()=>{
    const name=b.dataset.nav;
    if(name==='wishlist')openCollection('Wishlist');
    else showScreen(name);
  });
  document.querySelectorAll('[data-room-page]').forEach(b=>b.onclick=()=>{
    $('.room-panels').dataset.page=b.dataset.roomPage;
    document.querySelectorAll('[data-room-page]').forEach(x=>x.setAttribute('aria-pressed',String(x===b)));
  });
  document.querySelectorAll('[data-room-action]').forEach(b=>b.onclick=()=>{
    const action=b.dataset.roomAction;
    if(Object.hasOwn(categories,action)){openCollection(action);return;}
    if(action==='discover'){
        category='Games';editor();
        const pc=$('#item-dialog');pc.classList.add('crt');
        pc.addEventListener('close',()=>pc.classList.remove('crt'),{once:true});
        pc.querySelector('input[type=search]')?.focus();return;
      }
    $('#dialog-title').textContent='MY COLLECTIONS';oldContent.replaceChildren();
    const choices=el('div',undefined,'collection-choices');
    Object.keys(categories).filter(t=>t!=='Wishlist').forEach(t=>choices.append(button(t,()=>openCollection(t))));
    oldContent.append(choices);dialog.showModal();
  });
})();
