Set-Location 'D:\CarpetaDeJuan\Game Modding\Github Repositories\Obenseuer-SkillsPack'
git add Skills Pack CHANGELOG.md _commit_slots.ps1
git commit -q -m "Thief: wear gloves and shoes with Use/quick-move, stock more shops (1.7.5-1.7.6)" -m "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>" -m "Claude-Session: https://claude.ai/code/session_01CAXqKQgAnv5yfQR1LGZczG"
$ErrorActionPreference='Continue'
git push origin HEAD 2>&1 | Out-String
git log --oneline | Select-Object -First 1
