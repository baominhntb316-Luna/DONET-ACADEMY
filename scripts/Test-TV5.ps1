$ErrorActionPreference="Stop"
$base="http://127.0.0.1:5129/api/"
function Call([string]$method,[string]$path,$body=$null,[string]$token="",[int]$expect=200){
 $r=@{Uri=("$base"+$path);Method=$method;ContentType="application/json";SkipHttpErrorCheck=$true}
 if($token){$r.Headers=@{Authorization="Bearer $token"}}
 if($null -ne $body){$r.Body=($body|ConvertTo-Json -Depth 8)}
 $res=Invoke-WebRequest @r
 if([int]$res.StatusCode -ne $expect){throw "$method $path expected $expect got $($res.StatusCode)"}
 Write-Host "PASS TV5 $method $path -> $expect"
 if($res.Content){return $res.Content|ConvertFrom-Json}
}
$student=Call POST "auth/login" @{username="an.student@donet.academy";password=$env:Tv1__DemoPassword;role="HocSinh"}
$teacher=Call POST "auth/login" @{username="binh.teacher@donet.academy";password=$env:Tv1__DemoPassword;role="GiaoVien"}
$admin=Call POST "auth/login" @{username=$env:Tv1__AdminEmail;password=$env:Tv1__AdminPassword;role="Admin"}
$before=Call GET "tv5/student/wallet" $null $student.accessToken
$init=Call POST "tv5/student/topup" @{amount=50000} $student.accessToken
if(!$init.success){throw "Init topup failed"}
$opts=Call GET "profiles/options"
$email="tv5-"+[guid]::NewGuid().ToString("N")+"@example.test"
$pass="Demo-"+[guid]::NewGuid().ToString("N")+"Aa9!"
Call POST "auth/register" @{hoTen="Wallet Test";email=$email;soDienThoai=("09{0:D8}" -f (Get-Random -Minimum 10000000 -Maximum 99999999));password=$pass;confirmPassword=$pass;role="HocSinh";maKhoiLop=$opts.grades[0].id;maToHopMon=$opts.combinations[0].id} "" 201
$other=Call POST "auth/login" @{username=$email;password=$pass;role="HocSinh"}
$req=@{maGiaoDichCong=$init.maGiaoDichCong;amount=50000}
Call POST "tv5/student/demo-confirm" $req $other.accessToken 404
$wrong=Call POST "tv5/student/demo-confirm" @{maGiaoDichCong=$init.maGiaoDichCong;amount=60000} $student.accessToken
if($wrong.success){throw "Wrong amount credited"}
$ok=Call POST "tv5/student/demo-confirm" $req $student.accessToken
if(!$ok.success -or $ok.newBalance -ne ($before.wallet.soDuKhaDung+50000)){throw "Incorrect credit"}
$repeat=Call POST "tv5/student/demo-confirm" $req $student.accessToken
if(!$repeat.success -or $repeat.newBalance -ne $ok.newBalance){throw "Duplicate credit"}
Call GET "tv5/teacher/wallet" $null $student.accessToken 403
$tw=Call GET "tv5/teacher/wallet" $null $teacher.accessToken
Call GET "tv5/teacher/revenue" $null $teacher.accessToken
Call GET "tv5/admin/revenue" $null $admin.accessToken
Call GET "tv5/admin/payouts" $null $admin.accessToken
Call GET "tv5/admin/payouts" $null $teacher.accessToken 403
Write-Host "TV5 smoke passed"
