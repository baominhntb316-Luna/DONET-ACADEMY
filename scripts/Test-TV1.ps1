param([string]$BaseUrl="http://localhost:5129",[string]$AdminEmail="admin@donet.academy")
$ErrorActionPreference="Stop"
$adminPassword=$env:Tv1__AdminPassword
if([string]::IsNullOrWhiteSpace($adminPassword)){$adminPassword=Read-Host "Admin demo password"}
function Call([string]$method,[string]$path,$body=$null,[string]$token="",[int]$expect=200){
  $request=@{Method=$method;Uri=("$BaseUrl"+$path);ContentType="application/json";SkipHttpErrorCheck=$true}
  if($token){$request.Headers=@{Authorization="Bearer $token"}}
  if($null -ne $body){$request.Body=($body|ConvertTo-Json -Depth 8)}
  $res=Invoke-WebRequest @request
  if([int]$res.StatusCode -ne $expect){throw "$method $path expected $expect got $($res.StatusCode)"}
  Write-Host "PASS $method $path -> $expect"
  if($res.Content){try{return $res.Content|ConvertFrom-Json}catch{return $res.Content}}
}
# Requires PowerShell 7+ and a running Development backend.
$admin=Call POST "/api/auth/login" @{username=$AdminEmail;password=$adminPassword;role="Admin"}
$opts=Call GET "/api/profiles/options"
$suffix=[guid]::NewGuid().ToString("N")
$pass="Smoke-"+[guid]::NewGuid().ToString("N")+"A9!"
$studentEmail="tv1-student-$suffix@example.test"
$teacherEmail="tv1-teacher-$suffix@example.test"
Call POST "/api/auth/register" @{hoTen="Smoke Student";email=$studentEmail;soDienThoai="0901234567";password=$pass;confirmPassword=$pass;role="HocSinh";maKhoiLop=$opts.grades[0].id;maToHopMon=$opts.combinations[0].id} "" 201
Call POST "/api/auth/login" @{username=$studentEmail;password="wrong";role="HocSinh"} "" 401
$student=Call POST "/api/auth/login" @{username=$studentEmail;password=$pass;role="HocSinh"}
$me=Call GET "/api/auth/me" $null $student.accessToken
Call GET "/api/admin/users" $null $student.accessToken 403
Call GET "/api/profiles/me" $null $student.accessToken
Call PUT "/api/profiles/me" @{hoTen="Updated Smoke Student";soDienThoai="0901234567";timezone="Asia/Ho_Chi_Minh"} $student.accessToken 204
$profile=Call GET "/api/profiles/me" $null $student.accessToken
if($profile.hoTen -ne "Updated Smoke Student"){throw "Profile update not persisted"}
Call POST "/api/auth/register" @{hoTen="Duplicate";email=$studentEmail;soDienThoai="0901234567";password=$pass;confirmPassword=$pass;role="HocSinh";maKhoiLop=$opts.grades[0].id;maToHopMon=$opts.combinations[0].id} "" 400
Call POST "/api/auth/register" @{hoTen="Smoke Teacher";email=$teacherEmail;soDienThoai="0901234568";password=$pass;confirmPassword=$pass;role="GiaoVien";maMonHoc=$opts.subjects[0].id;bangCapChungChi="Chung chi demo";urlHoSo="https://example.test/cv.pdf"} "" 201
$teacher=Call POST "/api/auth/login" @{username=$teacherEmail;password=$pass;role="GiaoVien"}
$teacherMe=Call GET "/api/auth/me" $null $teacher.accessToken
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{approve=$false;reason="Bo sung ho so";retryAfter=[datetime]::UtcNow.AddDays(7)} $admin.accessToken 204
$rejected=Call GET "/api/profiles/teacher/status" $null $teacher.accessToken
if($rejected.status -ne "TuChoi" -or $rejected.canResubmit){throw "Rejected teacher status invalid"}
Call POST "/api/profiles/teacher/resubmit" @{bangCapChungChi="New certificate";urlHoSo="https://example.test/new.pdf"} $teacher.accessToken 409
# A separate account checks the approved path.
$teacherEmail="tv1-approved-$suffix@example.test"
Call POST "/api/auth/register" @{hoTen="Approved Teacher";email=$teacherEmail;soDienThoai="0901234569";password=$pass;confirmPassword=$pass;role="GiaoVien";maMonHoc=$opts.subjects[0].id;bangCapChungChi="Chung chi demo";urlHoSo="https://example.test/cv.pdf"} "" 201
$teacher=Call POST "/api/auth/login" @{username=$teacherEmail;password=$pass;role="GiaoVien"}
$teacherMe=Call GET "/api/auth/me" $null $teacher.accessToken
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{approve=$true} $admin.accessToken 204
Call POST "/api/profiles/teacher/subjects" @{maMonHoc=$opts.subjects[1].id;trinhDo="Thac si";giaTienMoiGio=150000} $teacher.accessToken 201
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/subjects/$($opts.subjects[1].id)/review" @{approve=$false} $admin.accessToken 204
Call POST "/api/profiles/teacher/subjects" @{maMonHoc=$opts.subjects[1].id;trinhDo="Thac si updated";giaTienMoiGio=150000} $teacher.accessToken 204
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/subjects/$($opts.subjects[1].id)/review" @{approve=$true} $admin.accessToken 204
$notices=Call GET "/api/notifications" $null $teacher.accessToken
$notice=@($notices)[0]
if(!$notice){throw "Expected approval notification"}
Call PUT "/api/notifications/$($notice.maThongBao)/read" $null $student.accessToken 404
Call PUT "/api/notifications/$($notice.maThongBao)/read" $null $teacher.accessToken 204
Call PUT "/api/profiles/following/$($teacherMe.maHoSoGiaoVien)" $null $student.accessToken 204
Call GET "/api/profiles/following" $null $student.accessToken
Call DELETE "/api/profiles/following/$($teacherMe.maHoSoGiaoVien)" $null $student.accessToken 204
$allUsers=Call GET "/api/admin/users" $null $admin.accessToken
if(($allUsers|Where-Object {$_.id -eq $teacherMe.maTaiKhoan}).role -ne "GiaoVien"){throw "Teacher role mismatch"}
if(($allUsers|Where-Object {$_.email -eq $AdminEmail}).role -ne "Admin"){throw "Admin role mismatch"}
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/subjects/$($opts.subjects[1].id)/review" @{approve=$false;revoke=$true;reason="Can bo sung"} $admin.accessToken 204
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{approve=$false;reason="Stale reject";retryAfter=[datetime]::UtcNow.AddDays(7)} $admin.accessToken 409
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{approve=$false;revoke=$true;reason="Thu hoi";retryAfter=[datetime]::UtcNow.AddDays(7)} $admin.accessToken 204
$revoked=Call GET "/api/profiles/teacher/status" $null $teacher.accessToken
if($revoked.status -ne "TuChoi" -or $revoked.canResubmit){throw "Revoked teacher status incorrect"}
Call PUT "/api/admin/settings" @{khoa="Announcement";giaTri="Smoke test";moTa="Demo"} $admin.accessToken 204
$created=Call POST "/api/premium/packages" @{tenGoi="Smoke 365 days";giaVND=999999;soNgay=365} $admin.accessToken 201
Call PUT "/api/premium/packages/$($created.maGoiPremium)" @{tenGoi="Smoke 366 days";giaVND=999999;soNgay=366} $admin.accessToken 204
Call POST "/api/premium/packages" @{tenGoi="Unauthorized";giaVND=100;soNgay=1} $student.accessToken 403
$packages=Call GET "/api/premium"
if(@($packages).Count -lt 2){throw "Expected demo premium packages"}
$package=@($packages)[0]
Call POST "/api/premium/purchase" @{packageId=$package.maGoiPremium;requestId=[guid]::NewGuid()} $student.accessToken 409
Call POST "/api/premium/purchase" @{packageId=$package.maGoiPremium;requestId=[guid]::NewGuid()} $teacher.accessToken 403
Call POST "/api/premium/purchase" @{packageId=-1;requestId=[guid]::NewGuid()} $student.accessToken 404
Call GET "/api/profiles/teacher/status" $null $teacher.accessToken
Call GET "/api/notifications/unread-count" $null $teacher.accessToken
Call PUT "/api/notifications/read-all" $null $teacher.accessToken 204
$count=Call GET "/api/notifications/unread-count" $null $teacher.accessToken
if($count.unread -ne 0){throw "Unread count after mark all"}
if($env:Tv1__DemoPassword){
    $demo=Call POST "/api/auth/login" @{username="an.student@donet.academy";password=$env:Tv1__DemoPassword;role="HocSinh"}
    $before=Call GET "/api/premium/me" $null $demo.accessToken
    $request=@{packageId=$package.maGoiPremium;requestId=[guid]::NewGuid()}
    $purchase=Call POST "/api/premium/purchase" $request $demo.accessToken
    if($purchase.replayed -or $purchase.soDuKhaDung -ne ($before.soDuKhaDung-$package.giaThang)){throw "Wrong first purchase debit"}
    $retry=Call POST "/api/premium/purchase" $request $demo.accessToken
    if(!$retry.replayed -or $retry.soDuKhaDung -ne $purchase.soDuKhaDung -or $retry.ngayHetHanPremium -ne $purchase.ngayHetHanPremium){throw "Replay debited or extended"}
    $other=@($packages)[1]
    Call POST "/api/premium/purchase" @{packageId=$other.maGoiPremium;requestId=$request.requestId} $demo.accessToken 409
    Call POST "/api/premium/purchase" @{packageId=$other.maGoiPremium;requestId=[guid]::NewGuid()} $demo.accessToken 409
    $renew=Call POST "/api/premium/purchase" @{packageId=$package.maGoiPremium;requestId=[guid]::NewGuid()} $demo.accessToken
    if($renew.soDuKhaDung -ne ($purchase.soDuKhaDung-$package.giaThang)){throw "Wrong renewal debit"}
    if(([datetime]$renew.ngayHetHanPremium - [datetime]$purchase.ngayHetHanPremium).TotalDays -ne $package.soNgay){throw "Wrong renewal duration"}
    $switchRequest=@{packageId=$other.maGoiPremium;requestId=[guid]::NewGuid();replaceExisting=$true}
    $switched=Call POST "/api/premium/purchase" $switchRequest $demo.accessToken
    if($switched.replayed -or $switched.soDuKhaDung -ne ($renew.soDuKhaDung-$other.giaThang)){throw "Wrong switch debit"}
    $status=Call GET "/api/premium/me" $null $demo.accessToken
    if(!$status.active -or $status.maGoiPremium -ne $other.maGoiPremium){throw "Wrong active package after switch"}
    $days=([datetime]$switched.ngayHetHanPremium - [datetime]::UtcNow).TotalDays
    if([math]::Abs($days-$other.soNgay) -gt 0.01){throw "Switch must start a new term"}
    $same=Call POST "/api/premium/purchase" $switchRequest $demo.accessToken
    if(!$same.replayed -or $same.soDuKhaDung -ne $switched.soDuKhaDung){throw "Duplicate switch"}
    $cancel=@{packageId=$status.maGoiPremium;expiryTicks=([datetime]$status.ngayHetHanPremium).Ticks}
    Call POST "/api/premium/cancel" @{packageId=$package.maGoiPremium;expiryTicks=$cancel.expiryTicks} $demo.accessToken 409
    Call POST "/api/premium/cancel" $cancel $teacher.accessToken 403
    Call POST "/api/premium/cancel" $cancel $demo.accessToken 204
    Call POST "/api/premium/cancel" $cancel $demo.accessToken 204
    $free=Call GET "/api/premium/me" $null $demo.accessToken
    if($free.active -or $null -ne $free.maGoiPremium -or $free.soDuKhaDung -ne $switched.soDuKhaDung){throw "Cancel changed balance or left Premium active"}
    $replayAfterCancel=Call POST "/api/premium/purchase" $switchRequest $demo.accessToken
    if(!$replayAfterCancel.replayed -or $null -ne $replayAfterCancel.ngayHetHanPremium){throw "Old request reactivated cancelled package"}
    Write-Host "PASS Premium purchase, renewal, switch, cancellation, replay"
}

Call PUT "/api/admin/users/$($me.maTaiKhoan)/lock" @{locked=$true;reason="Smoke test"} $admin.accessToken 204
Call GET "/api/auth/me" $null $student.accessToken 401
Call PUT "/api/admin/users/$($me.maTaiKhoan)/lock" @{locked=$false} $admin.accessToken 204
$student=Call POST "/api/auth/login" @{username=$studentEmail;password=$pass;role="HocSinh"}
$newPass="Updated-"+[guid]::NewGuid().ToString("N")+"A9!"
Call POST "/api/auth/change-password" @{oldPassword=$pass;newPassword=$newPass;confirmPassword=$newPass} $student.accessToken 204
Call GET "/api/auth/me" $null $student.accessToken 401
$student=Call POST "/api/auth/login" @{username=$studentEmail;password=$newPass;role="HocSinh"}
Call POST "/api/auth/logout" $null $student.accessToken 204
Call GET "/api/auth/me" $null $student.accessToken 401
Write-Host "TV1 smoke checks completed (demo only)."
