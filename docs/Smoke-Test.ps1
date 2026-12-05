param([string]$Base = 'http://localhost:5080/api')
$ErrorActionPreference = 'Stop'
function Call-Api($Session, [string]$Method, [string]$Path, $Body=$null) {
  $args = @{Uri="$Base$Path"; Method=$Method; WebSession=$Session; ErrorAction='Stop'}
  if($Method -ne 'GET') {
    $token = (Invoke-RestMethod -Uri "$Base/auth/csrf" -WebSession $Session).token
    $args.Headers = @{'X-CSRF-TOKEN'=$token}
    if($null -ne $Body) {$args.ContentType='application/json'; $args.Body=ConvertTo-Json -InputObject $Body -Depth 10 -Compress}
  }
  Invoke-RestMethod @args
}
function Login([string]$Role) {
  $s = New-Object Microsoft.PowerShell.Commands.WebRequestSession
  Call-Api $s POST '/auth/login' @{email="$Role@eduhub.demo";password='EduHub@2026'} | Out-Null
  $me = Call-Api $s GET '/auth/me'
  if(-not $me.authenticated -or -not ($me.roles -contains $Role)) {throw "Role login failed: $Role"}
  return $s
}
function Check($Condition,[string]$Message) {if(-not $Condition){throw $Message}; Write-Host "PASS: $Message"}
$inst=Login 'instructor'; $admin=Login 'admin'; $student=Login 'student'
Check $true 'All demo roles sign in'
$stamp=Get-Date -Format 'yyyyMMddHHmmss'
$c=Call-Api $inst POST '/instructor/courses' @{title="Smoke course $stamp";description='Automated demo course for acceptance checks.';categoryId=1;level='Beginner';price=0;thumbnailUrl=''}
$s=Call-Api $inst POST "/instructor/courses/$($c.id)/sections" @{title='Test section';sortOrder=1}
$l=Call-Api $inst POST "/instructor/sections/$($s.id)/lessons" @{title='Test lesson';videoUrl='https://interactive-examples.mdn.mozilla.net/media/cc0-videos/flower.mp4';durationSeconds=5;sortOrder=1}
Call-Api $inst PUT "/instructor/courses/$($c.id)/quiz" @{passPercent=60;questions=@(@{text='2+2?';optionA='4';optionB='3';optionC='2';optionD='1';correctOption=0})} | Out-Null
Call-Api $inst POST "/instructor/courses/$($c.id)/status/Pending" | Out-Null
Call-Api $admin POST "/admin/courses/$($c.id)/status/Published" | Out-Null
Check $true 'Instructor creation and admin publish'
Call-Api $student POST "/courses/$($c.id)/enroll" | Out-Null
Call-Api $student POST "/courses/$($c.id)/enroll" | Out-Null
Call-Api $student POST "/student/lessons/$($l.id)/complete" | Out-Null
$learn=Call-Api $student GET "/student/courses/$($c.id)/learn"
Check ($learn.progress -eq 100) 'Progress persisted at 100%'
$q=Call-Api $student GET "/student/courses/$($c.id)/quiz"
$answers=@{}; $answers[[string]$q.questions[0].id]=0
$r=Call-Api $student POST "/student/courses/$($c.id)/quiz" @{answers=$answers}
Check $r.passed 'Quiz passes'
$cert=Call-Api $student POST "/student/courses/$($c.id)/certificate"
$verified=Call-Api $student GET "/certificates/$($cert.code)"
Check ($verified.course -eq "Smoke course $stamp") 'Certificate verification works'
$denied=$false
try {Call-Api $student GET '/admin/stats' | Out-Null} catch {if([int]$_.Exception.Response.StatusCode -eq 403){$denied=$true}else{throw}}
Check $denied 'Student cannot read admin stats'
Write-Host 'Smoke tests passed. Test data remains in the local database.'
