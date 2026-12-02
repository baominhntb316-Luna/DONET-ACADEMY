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
Call POST "/api/auth/register" @{hoTen="Smoke Teacher";email=$teacherEmail;soDienThoai="0901234568";password=$pass;confirmPassword=$pass;role="GiaoVien";maMonHoc=$opts.subjects[0].id;bangCapChungChi="Chung chi demo";urlHoSo="https://example.test/cv.pdf"} "" 201
$teacher=Call POST "/api/auth/login" @{username=$teacherEmail;password=$pass;role="GiaoVien"}
$teacherMe=Call GET "/api/auth/me" $null $teacher.accessToken
Call PUT "/api/admin/teachers/$($teacherMe.maHoSoGiaoVien)/review" @{approve=$true} $admin.accessToken 204
$notices=Call GET "/api/notifications" $null $teacher.accessToken
$notice=@($notices)[0]
if(!$notice){throw "Expected approval notification"}
Call PUT "/api/notifications/$($notice.maThongBao)/read" $null $student.accessToken 404
Call PUT "/api/notifications/$($notice.maThongBao)/read" $null $teacher.accessToken 204
Call PUT "/api/profiles/following/$($teacherMe.maHoSoGiaoVien)" $null $student.accessToken 204
Call GET "/api/profiles/following" $null $student.accessToken
Call DELETE "/api/profiles/following/$($teacherMe.maHoSoGiaoVien)" $null $student.accessToken 204
Call PUT "/api/admin/settings" @{khoa="Announcement";giaTri="Smoke test";moTa="Demo"} $admin.accessToken 204
Call POST "/api/premium/purchase" @{packageId=1;requestId=[guid]::NewGuid()} $student.accessToken 503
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
