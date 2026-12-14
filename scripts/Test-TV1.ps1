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
function ReviewVersion([int]$id) {
    $rows=Call GET "/api/admin/teachers" $null $admin.accessToken
    return ($rows | Where-Object id -eq $id).rowVersion ?? "initial"
}
# Requires PowerShell 7+ and a running Development backend.
$admin=Call POST "/api/auth/login" @{username=$AdminEmail;password=$adminPassword;role="Admin"}
$opts=Call GET "/api/profiles/options"
$suffix=[guid]::NewGuid().ToString("N")
$pass="Smoke-"+[guid]::NewGuid().ToString("N")+"A9!"
$studentEmail="tv1-student-$suffix@example.test"
$teacherEmail="tv1-teacher-$suffix@example.test"
# Phone must be a valid unique VN mobile number -> random per run.
$phoneBase=Get-Random -Minimum 10000000 -Maximum 99999000
$studentPhone="09{0:D8}" -f $phoneBase; $teacherPhone="09{0:D8}" -f ($phoneBase+1); $approvedPhone="09{0:D8}" -f ($phoneBase+2)
Call POST "/api/auth/register" @{hoTen="Smoke Student";email=$studentEmail;soDienThoai=$studentPhone;password=$pass;confirmPassword=$pass;role="HocSinh";maKhoiLop=$opts.grades[0].id;maToHopMon=$opts.combinations[0].id} "" 201
Call POST "/api/auth/login" @{username=$studentEmail;password="wrong";role="HocSinh"} "" 401
$student=Call POST "/api/auth/login" @{username=$studentEmail;password=$pass;role="HocSinh"}
$me=Call GET "/api/auth/me" $null $student.accessToken
Call GET "/api/admin/users" $null $student.accessToken 403
Call GET "/api/profiles/me" $null $student.accessToken
Call PUT "/api/profiles/me" @{hoTen="Test";soDienThoai="abc";timezone="Asia/Ho_Chi_Minh"} $student.accessToken 400
Call PUT "/api/profiles/me" @{hoTen="Test";soDienThoai=$studentPhone;timezone="Mars/Olympus"} $student.accessToken 400
Call PUT "/api/profiles/me" @{hoTen="Updated Smoke Student";soDienThoai=$studentPhone;timezone="Asia/Ho_Chi_Minh"} $student.accessToken 204
$profile=Call GET "/api/profiles/me" $null $student.accessToken
if($profile.hoTen -ne "Updated Smoke Student"){throw "Profile update not persisted"}
Call POST "/api/auth/register" @{hoTen="Duplicate";email=$studentEmail;soDienThoai=$studentPhone;password=$pass;confirmPassword=$pass;role="HocSinh";maKhoiLop=$opts.grades[0].id;maToHopMon=$opts.combinations[0].id} "" 400
Call POST "/api/auth/register" @{hoTen="Smoke Teacher";email=$teacherEmail;soDienThoai=$teacherPhone;password=$pass;confirmPassword=$pass;role="GiaoVien";maMonHoc=$opts.subjects[0].id;bangCapChungChi="Chung chi demo";urlHoSo="https://example.test/cv.pdf"} "" 201
$teacher=Call POST "/api/auth/login" @{username=$teacherEmail;password=$pass;role="GiaoVien"}
$teacherMe=Call GET "/api/auth/me" $null $teacher.accessToken
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{version=(ReviewVersion $teacherMe.maHoSoGiaoVien);approve=$false;reason="Bo sung ho so";retryAfter=[datetime]::UtcNow.AddDays(7)} $admin.accessToken 204
$rejected=Call GET "/api/profiles/teacher/status" $null $teacher.accessToken
if($rejected.status -ne "TuChoi" -or $rejected.canResubmit){throw "Rejected teacher status invalid"}
Call POST "/api/profiles/teacher/resubmit" @{bangCapChungChi="New certificate";urlHoSo="https://example.test/new.pdf"} $teacher.accessToken 409
# A separate account checks the approved path.
$teacherEmail="tv1-approved-$suffix@example.test"
Call POST "/api/auth/register" @{hoTen="Approved Teacher";email=$teacherEmail;soDienThoai=$approvedPhone;password=$pass;confirmPassword=$pass;role="GiaoVien";maMonHoc=$opts.subjects[0].id;bangCapChungChi="Chung chi demo";urlHoSo="https://example.test/cv.pdf"} "" 201
$teacher=Call POST "/api/auth/login" @{username=$teacherEmail;password=$pass;role="GiaoVien"}
$teacherMe=Call GET "/api/auth/me" $null $teacher.accessToken
Call POST "/api/profiles/teacher/subjects" @{maMonHoc=$opts.subjects[1].id;trinhDo="Thac si";giaTienMoiGio=150000} $teacher.accessToken 201
$beforeReview=ReviewVersion $teacherMe.maHoSoGiaoVien
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{version=(ReviewVersion $teacherMe.maHoSoGiaoVien);approve=$true} $admin.accessToken 204
$pending=Call GET "/api/profiles/teacher/status" $null $teacher.accessToken
if ($pending.subjects.Count -ne 2 -or @($pending.subjects | Where-Object status -ne "ChoDuyet").Count -ne 0) { throw "Profile approval changed a subject decision" }
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{version=$beforeReview;approve=$false;revoke=$true;reason="Stale";retryAfter=[datetime]::UtcNow.AddDays(7)} $admin.accessToken 409
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/subjects/$($opts.subjects[0].id)/review" @{approve=$true} $admin.accessToken 204
$reviewRows=Call GET "/api/admin/teachers" $null $admin.accessToken
$otherSubject=($reviewRows | Where-Object id -eq $teacherMe.maHoSoGiaoVien).subjectReviews | Where-Object id -eq $opts.subjects[1].id
if ($otherSubject.status -ne "ChoDuyet" -or $otherSubject.qualification -ne "Thac si") { throw "Second subject lost its independent decision or qualification" }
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
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{version=(ReviewVersion $teacherMe.maHoSoGiaoVien);approve=$false;reason="Stale reject";retryAfter=[datetime]::UtcNow.AddDays(7)} $admin.accessToken 409
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{version=(ReviewVersion $teacherMe.maHoSoGiaoVien);approve=$false;revoke=$true;reason="Thu hoi";retryAfter=[datetime]::UtcNow.AddDays(7)} $admin.accessToken 204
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
$accountPath="/api/admin/users/$($me.maTaiKhoan)"
$details=Call GET $accountPath $null $admin.accessToken
if ($details.emailConfirmed -ne $false -or $details.studentId -ne $me.maHoSoHocSinh) { throw "Wrong account detail" }
Call PUT "$accountPath/role" @{role="GiaoVien";grant=$true;version=$details.sessionVersion} $admin.accessToken 204
$asTeacher=Call POST "/api/auth/login" @{username=$studentEmail;password=$newPass;role="GiaoVien"}
$teacherPortal=Call GET "/api/auth/me" $null $asTeacher.accessToken
if ($teacherPortal.role -ne "GiaoVien" -or !$teacherPortal.maHoSoGiaoVien) { throw "Cannot use secondary teacher role" }
Call GET "/api/profiles/study" $null $asTeacher.accessToken 403
$details=Call GET $accountPath $null $admin.accessToken
Call PUT "$accountPath/role" @{role="GiaoVien";grant=$false;version=$details.sessionVersion} $admin.accessToken 204
Call GET "/api/auth/me" $null $asTeacher.accessToken 401
$customRole="TroGiang"+$suffix.Substring(0,8)
Call POST "/api/admin/roles" @{name=$customRole;description="Quyền bổ sung"} $admin.accessToken 201
Call PUT "/api/admin/roles/$customRole" @{description="Trợ giảng"} $admin.accessToken 204
$details=Call GET $accountPath $null $admin.accessToken
Call PUT "$accountPath/role" @{role=$customRole;grant=$true;version=$details.sessionVersion} $admin.accessToken 204
Call PUT "$accountPath/role" @{role="HocSinh";grant=$false;version=$details.sessionVersion} $admin.accessToken 409
$details=Call GET $accountPath $null $admin.accessToken
Call PUT "$accountPath/role" @{role="HocSinh";grant=$false;version=$details.sessionVersion} $admin.accessToken 409
Call DELETE "/api/admin/roles/$customRole" $null $admin.accessToken 409
Call PUT "$accountPath/role" @{role=$customRole;grant=$false;version=$details.sessionVersion} $admin.accessToken 204
Call DELETE "/api/admin/roles/$customRole" $null $admin.accessToken 204
Call DELETE "/api/admin/roles/Admin" $null $admin.accessToken 409
Call PUT "/api/admin/settings" @{khoa="DemoTerm";giaTri="HK1";moTa="Học kỳ"} $admin.accessToken 204
Write-Host "TV1 smoke checks completed (demo only)."
