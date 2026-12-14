(() => {
  const $ = (id) => document.getElementById(id);
  const state = { accessToken: sessionStorage.getItem("safit.accessToken"), refreshToken: sessionStorage.getItem("safit.refreshToken"), connection: null, filter: "all", notifications: [], refreshing: null };
  const API = "";
  const escapeHtml = (value) => String(value ?? "").replace(/[&<>"']/g, (c) => ({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
  const setMessage = (id, message, error = false) => { const el=$(id); el.textContent=message||""; el.classList.toggle("error",!!error); };
  const showDashboard = (yes) => { $("loginSection").classList.toggle("hidden",yes); $("dashboard").classList.toggle("hidden",!yes); $("logoutButton").classList.toggle("hidden",!yes); };
  const setConnection = (status) => {
    $("connectionText").textContent=status; $("connectionStat").textContent=status==="Connected"?"Online":status==="Connecting"?"Connecting":"Offline";
    $("connectionDot").className="status-dot "+(status==="Connected"?"online":"offline");
  };
  const logEvent = (name, detail) => {
    const log=$("eventLog"); const empty=log.querySelector(".empty-state"); if(empty) empty.remove();
    const row=document.createElement("div"); row.className="event-row";
    const now=new Date().toLocaleTimeString("ru-RU",{hour:"2-digit",minute:"2-digit",second:"2-digit"});
    row.innerHTML='<span class="event-time">'+escapeHtml(now)+'</span><div><div class="event-name">'+escapeHtml(name)+'</div><div class="event-detail">'+escapeHtml(typeof detail==="string"?detail:JSON.stringify(detail??{}))+'</div></div>';
    log.prepend(row); while(log.children.length>35) log.lastElementChild.remove();
  };
  async function refreshTokens() {
    if(state.refreshing) return state.refreshing;
    state.refreshing=(async()=>{
      if(!state.accessToken||!state.refreshToken) throw new Error("Сессия завершена. Войдите снова.");
      const response=await fetch(API+"/api/auth/refresh",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({accessToken:state.accessToken,refreshToken:state.refreshToken})});
      if(!response.ok) throw new Error("Не удалось обновить сессию. Войдите снова.");
      const data=await response.json(); saveTokens(data); return data.accessToken;
    })();
    try{return await state.refreshing;}finally{state.refreshing=null;}
  }
  function saveTokens(data) {
    state.accessToken=data.accessToken; state.refreshToken=data.refreshToken;
    sessionStorage.setItem("safit.accessToken",state.accessToken); sessionStorage.setItem("safit.refreshToken",state.refreshToken);
  }
  async function api(path, options={}, retry=true) {
    const headers={...(options.headers||{})};
    if(state.accessToken) headers.Authorization="Bearer "+state.accessToken;
    if(options.body && !headers["Content-Type"]) headers["Content-Type"]="application/json";
    let response=await fetch(API+path,{...options,headers});
    if(response.status===401 && retry && state.refreshToken) {
      try { await refreshTokens(); return api(path,options,false); }
      catch(e) { clearSession(); throw e; }
    }
    if(!response.ok) {
      let message="Ошибка "+response.status;
      try { const data=await response.json(); message=data.message||data.title||data.error||message; } catch {}
      throw new Error(message);
    }
    if(response.status===204) return null;
    const type=response.headers.get("content-type")||"";
    return type.includes("application/json")?response.json():null;
  }
  function clearSession() {
    state.accessToken=null; state.refreshToken=null; sessionStorage.removeItem("safit.accessToken"); sessionStorage.removeItem("safit.refreshToken");
    if(state.connection){state.connection.stop().catch(()=>{});state.connection=null;}
    setConnection("Offline"); showDashboard(false); $("userName").textContent="Гость"; $("userEmail").textContent="Войдите в аккаунт"; $("userAvatar").textContent="S";
  }
  async function loadProfile() {
    const user=await api("/api/auth/profile");
    const full=[user.firstName,user.lastName].filter(Boolean).join(" ")||user.username||user.email||"Пользователь";
    $("userName").textContent=full; $("userEmail").textContent=user.email||user.username||"";
    $("userAvatar").textContent=(user.firstName||user.username||"S").charAt(0).toUpperCase();
    $("welcomeName").textContent=(user.firstName||user.username||"в SaFit")+"!";
  }
  const timeAgo = (value) => {
    if(!value) return "Недавно";
    const date=new Date(value); if(Number.isNaN(date.getTime())) return "";
    return date.toLocaleString("ru-RU",{day:"2-digit",month:"short",hour:"2-digit",minute:"2-digit"});
  };
  function renderNotifications() {
    const list=$("notificationsList");
    const filtered=state.notifications.filter(n=>state.filter==="all"||(state.filter==="unread"?!n.isRead:n.isRead));
    $("totalCount").textContent=state.notifications.length;
    $("unreadCount").textContent=state.notifications.filter(n=>!n.isRead).length;
    if(!filtered.length){list.innerHTML='<div class="empty-state">Здесь пока нет уведомлений.</div>';return;}
    list.innerHTML=filtered.map(n=>{
      const id=escapeHtml(n.id); const unread=!n.isRead;
      const symbol=({Success:"✓",Info:"i",Warning:"!",Error:"×",Wardrobe:"✳",Outfit:"◇",Event:"◷"})[n.type]||"•";
      return '<div class="notification-item '+(unread?"unread":"")+'"><div class="notification-icon">'+symbol+'</div><div class="notification-body"><strong>'+escapeHtml(n.title||"Уведомление")+'</strong><p>'+escapeHtml(n.message||"")+'</p><div class="notification-meta">'+escapeHtml(n.category||n.type||"SaFit")+' · '+escapeHtml(timeAgo(n.createdAt))+(unread?' · Новое':'')+'</div></div><div class="notification-actions">'+(unread?'<button class="icon-button" data-action="read" data-id="'+id+'" title="Отметить прочитанным">✓</button>':'')+'<button class="icon-button" data-action="delete" data-id="'+id+'" title="Удалить">×</button></div></div>';
    }).join("");
  }
  async function loadNotifications() {
    const [page,count]=await Promise.all([api("/api/notifications?page=1&pageSize=50"),api("/api/notifications/unread-count")]);
    state.notifications=page.items||[]; $("totalCount").textContent=page.total??state.notifications.length; $("unreadCount").textContent=count.count??0; renderNotifications();
  }
  async function connectSignalR() {
    if(!window.signalR){setConnection("Offline");logEvent("SignalR library unavailable","Проверьте доступ к CDN");return;}
    if(state.connection) await state.connection.stop().catch(()=>{});
    const connection=new signalR.HubConnectionBuilder().withUrl("/hubs/notifications",{accessTokenFactory:()=>state.accessToken||""}).withAutomaticReconnect().configureLogging(signalR.LogLevel.Warning).build();
    state.connection=connection;
    connection.on("ReceiveNotification",async n=>{logEvent("ReceiveNotification",n);try{await loadNotifications();}catch(e){logEvent("Reload failed",e.message);}});
    connection.on("UnreadCountUpdated",count=>{ $("unreadCount").textContent=count; logEvent("UnreadCountUpdated",{count}); });
    connection.on("NotificationRead",async id=>{logEvent("NotificationRead",{id});try{await loadNotifications();}catch{}});
    connection.on("WardrobeChanged",async payload=>{logEvent("WardrobeChanged",payload);try{await loadNotifications();}catch{}});
    connection.on("OutfitChanged",payload=>logEvent("OutfitChanged",payload));
    connection.on("EventChanged",payload=>logEvent("EventChanged",payload));
    connection.on("UserOnline",id=>logEvent("UserOnline",{userId:id}));
    connection.on("UserOffline",id=>logEvent("UserOffline",{userId:id}));
    connection.onreconnecting(error=>{setConnection("Connecting");logEvent("SignalR reconnecting",error?.message||"");});
    connection.onreconnected(id=>{setConnection("Connected");logEvent("SignalR reconnected",{connectionId:id});});
    connection.onclose(error=>{setConnection("Offline");logEvent("SignalR closed",error?.message||"");});
    setConnection("Connecting");
    try{await connection.start();setConnection("Connected");logEvent("SignalR connected","Подключение к /hubs/notifications установлено");}
    catch(e){setConnection("Offline");logEvent("SignalR connection error",e.message);}
  }
  async function enterApp() {
    showDashboard(true);
    await loadProfile();
    await loadNotifications();
    logEvent("Authentication","Профиль загружен, JWT принят сервером");
    await connectSignalR();
  }
  $("loginForm").addEventListener("submit",async e=>{
    e.preventDefault(); const button=e.currentTarget.querySelector("button"); button.disabled=true; button.textContent="Входим…"; setMessage("loginMessage","");
    try{
      const response=await fetch(API+"/api/auth/login",{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({emailOrUsername:$("loginInput").value.trim(),password:$("passwordInput").value})});
      if(!response.ok){let msg="Не удалось войти ("+response.status+")";try{const d=await response.json();msg=d.message||d.title||msg;}catch{}throw new Error(msg);}
      saveTokens(await response.json()); await enterApp();
    }catch(error){setMessage("loginMessage",error.message,true);clearSession();}
    finally{button.disabled=false;button.innerHTML='Войти в SaFit <span>→</span>';}
  });
  $("logoutButton").addEventListener("click",async()=>{try{await api("/api/auth/logout",{method:"POST"});}catch{}clearSession();logEvent("Logout","Сессия завершена");});
  document.querySelectorAll(".filter-tab").forEach(button=>button.addEventListener("click",()=>{document.querySelectorAll(".filter-tab").forEach(b=>b.classList.remove("active"));button.classList.add("active");state.filter=button.dataset.filter;renderNotifications();}));
  $("notificationsList").addEventListener("click",async e=>{
    const button=e.target.closest("button[data-action]");if(!button)return;
    const id=button.dataset.id;button.disabled=true;
    try{if(button.dataset.action==="read")await api("/api/notifications/"+encodeURIComponent(id)+"/read",{method:"PUT"});else await api("/api/notifications/"+encodeURIComponent(id),{method:"DELETE"});await loadNotifications();}
    catch(error){logEvent("Notification action failed",error.message);button.disabled=false;}
  });
  $("markAllButton").addEventListener("click",async()=>{try{await api("/api/notifications/mark-all-read",{method:"POST"});await loadNotifications();logEvent("MarkAllRead","Все уведомления отмечены прочитанными");}catch(e){logEvent("MarkAllRead failed",e.message);}});
  $("wardrobeForm").addEventListener("submit",async e=>{
    e.preventDefault();const button=e.currentTarget.querySelector("button");button.disabled=true;button.textContent="Создаём…";setMessage("wardrobeMessage","");
    try{
      const item={photoUrl:"https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?w=600",color:$("itemColor").value.trim(),category:Number($("itemCategory").value),season:Number($("itemSeason").value),formality:Number($("itemFormality").value)};
      const created=await api("/api/wardrobeitems",{method:"POST",body:JSON.stringify(item)});
      setMessage("wardrobeMessage","Вещь создана. ID: "+(created?.id||"успешно")+". Ожидаем SignalR-событие.");
      logEvent("POST /api/wardrobeitems",{"status":"created","id":created?.id||null});
      await loadNotifications();
    }catch(error){setMessage("wardrobeMessage",error.message,true);logEvent("Wardrobe create failed",error.message);}
    finally{button.disabled=false;button.textContent="＋ Создать тестовую вещь";}
  });
  if(state.accessToken&&state.refreshToken){enterApp().catch(error=>{logEvent("Session restore failed",error.message);clearSession();});}
  else{showDashboard(false);setConnection("Offline");}
})();