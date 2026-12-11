using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace GamingAPI.UITests
{
    public class UITests
    {
        ChromeDriver driver;
        WebDriverWait wait;
        List<string> createdTeams;

        private const string HomeUrl = "https://localhost:7235";

        [SetUp]
        public void Setup()
        {
            driver = new ChromeDriver();
            driver.Manage().Window.Maximize();
            wait = new WebDriverWait(driver, TimeSpan.FromSeconds(5));
            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException), typeof(UnknownErrorException));
            createdTeams = new List<string>();
        }


        [Test]
        public void CreateTeam_AppearsInTable()
        {
            var team = CreateTeam();

            var cells = driver.FindElements(By.XPath($"//tr[td='{team}']/td"));

            Assert.That(cells[1].Text, Is.EqualTo(team));
            Assert.That(cells[2].Text, Is.EqualTo("0"));
            Assert.That(cells[3].Text, Is.EqualTo("0"));
        }

        [Test]
        public void CreateTeam_DuplicateName_ShowsErrorMessage()
        {
            var team = CreateTeam();

            SubmitTeamForm(team);

            var errorMessage = wait.Until(d => d.FindElement(By.CssSelector(".error-message")));
            Assert.That(errorMessage.Text, Does.Contain("already exists"));
            Assert.That(driver.FindElements(By.XPath($"//tr[td='{team}']")).Count, Is.EqualTo(1));
        }

        [Test]
        public void EditTeam_ChangesName()
        {
            var team = CreateTeam();
            OpenTeam(team);
            var newName = "ui" + DateTime.Now.Ticks;
            createdTeams.Add(newName);

            driver.FindElement(By.XPath("//a[text()='Edit']")).Click();
            var nameInput = driver.FindElement(By.Id("Name"));
            nameInput.Clear();
            nameInput.SendKeys(newName);
            driver.FindElement(By.CssSelector("#editTeamForm .submit-button")).Click();

            wait.Until(d => d.FindElement(By.CssSelector(".header h2")).Text.Contains(newName));
            Assert.That(driver.FindElement(By.CssSelector(".header h2")).Text, Does.Contain(newName));
        }

        [Test]
        public void DeleteTeam_RemovesRow()
        {
            var team = CreateTeam();

            driver.FindElement(By.XPath($"//tr[td='{team}']//button[@class='delete-button']")).Click();
            wait.Until(d => d.SwitchTo().Alert()).Accept();

            wait.Until(d => d.FindElements(By.XPath($"//tr[td='{team}']")).Count == 0);
            Assert.That(driver.FindElements(By.XPath($"//tr[td='{team}']")).Count, Is.EqualTo(0));
        }

        [Test]
        public void AddPlayer_AppearsInRoster()
        {
            var team = CreateTeam();
            OpenTeam(team);
            var nickname = NewNickname();

            AddPlayer(nickname, "27");

            var cells = driver.FindElements(By.XPath($"//tr[td='{nickname}']/td"));
            Assert.That(cells[1].Text, Is.EqualTo("27"));
            Assert.That(driver.FindElement(By.Id("rosterCount")).Text, Is.EqualTo("1"));
        }

        [Test]
        public void AddPlayer_TooYoung_ShowsErrorMessage()
        {
            var team = CreateTeam();
            OpenTeam(team);

            AddPlayer(NewNickname(), "15");

            var errorMessage = wait.Until(d => d.FindElement(By.CssSelector(".error-message")));
            Assert.That(errorMessage.Text, Does.Contain("age").IgnoreCase);
            Assert.That(driver.FindElement(By.Id("rosterCount")).Text, Is.EqualTo("0"));
        }

        [Test]
        public void CreateMatch_SameTeam_ShowsErrorMessage()
        {
            var team = CreateTeam();

            CreateMatch(team, team, "1", "0");

            var errorMessage = wait.Until(d => d.FindElement(By.CssSelector(".error-message")));
            Assert.That(errorMessage.Text, Does.Contain("against themselves"));
            Assert.That(driver.FindElements(By.XPath($"//tr[td='{team}']")).Count, Is.EqualTo(0));
        }


        [Test]
        public void RosterLimit_DeletePlayer_ThenAddAgain()
        {
            var team = CreateTeam();
            OpenTeam(team);

            var firstPlayer = NewNickname();
            AddPlayer(firstPlayer, "20");
            for (int i = 0; i < 4; i++)
            {
                AddPlayer(NewNickname(), "20");
            }

            var extraPlayer = NewNickname();
            AddPlayer(extraPlayer, "20");
            var errorMessage = wait.Until(d => d.FindElement(By.CssSelector(".error-message")));
            Assert.That(errorMessage.Text, Does.Contain("more than"));

            driver.FindElement(By.XPath($"//tr[td='{firstPlayer}']//button[@class='delete-button']")).Click();
            wait.Until(d => d.SwitchTo().Alert()).Accept();
            wait.Until(d => d.FindElement(By.Id("rosterCount")).Text == "4");
            AddPlayer(extraPlayer, "20");

            Assert.That(driver.FindElement(By.Id("rosterCount")).Text, Is.EqualTo("5"));
            Assert.That(driver.FindElements(By.XPath($"//tr[td='{extraPlayer}']")).Count, Is.EqualTo(1));
        }

        [Test]
        public void Transfer_PlayerThereAndBack()
        {
            var firstTeam = CreateTeam();
            var secondTeam = CreateTeam();
            OpenTeam(firstTeam);
            var player = NewNickname();
            var otherPlayer = NewNickname();
            AddPlayer(player, "20");
            AddPlayer(otherPlayer, "20");

            TransferPlayer(player, secondTeam);
            wait.Until(d => d.FindElement(By.Id("rosterCount")).Text == "1");

            OpenTeam(secondTeam);
            Assert.That(driver.FindElements(By.XPath($"//tr[td='{player}']")).Count, Is.EqualTo(1));

            TransferPlayer(player, firstTeam);
            wait.Until(d => d.FindElement(By.Id("rosterCount")).Text == "0");

            OpenTeam(firstTeam);
            Assert.That(driver.FindElement(By.Id("rosterCount")).Text, Is.EqualTo("2"));
            Assert.That(driver.FindElements(By.XPath($"//tr[td='{otherPlayer}']")).Count, Is.EqualTo(1));
        }

        [Test]
        public void Match_UpdatesTeamStatistics()
        {
            var firstTeam = CreateTeam();
            var secondTeam = CreateTeam();
            FillRoster(firstTeam);
            FillRoster(secondTeam);

            CreateMatch(firstTeam, secondTeam, "10", "5");
            CreateMatch(firstTeam, secondTeam, "7", "7");

            OpenTeam(firstTeam);
            Assert.That(driver.FindElement(By.Id("stat-total")).Text, Is.EqualTo("2"));
            Assert.That(driver.FindElement(By.Id("stat-wdl")).Text, Is.EqualTo("1 / 1 / 0"));
            Assert.That(driver.FindElement(By.Id("stat-points")).Text, Is.EqualTo("4"));

            OpenTeam(secondTeam);
            Assert.That(driver.FindElement(By.Id("stat-wdl")).Text, Is.EqualTo("0 / 1 / 1"));
            Assert.That(driver.FindElement(By.Id("stat-points")).Text, Is.EqualTo("1"));
        }

        [Test]
        public void SortByWins_WinnerIsHigher()
        {
            var loser = CreateTeam();
            var winner = CreateTeam();
            FillRoster(loser);
            FillRoster(winner);
            CreateMatch(loser, winner, "0", "3");

            driver.Navigate().GoToUrl($"{HomeUrl}/Team");
            driver.FindElement(By.Id("sortByWinsBtn")).Click();
            wait.Until(d => d.FindElement(By.Id("sortByWinsBtn")).Text.Contains("Reset"));

            var names = driver.FindElements(By.CssSelector("#teamsTable tbody td:nth-child(2)"));
            var winnerIndex = -1;
            var loserIndex = -1;
            for (int i = 0; i < names.Count; i++)
            {
                if (names[i].Text == winner)
                {
                    winnerIndex = i;
                }

                if (names[i].Text == loser)
                {
                    loserIndex = i;
                }
            }

            Assert.That(winnerIndex, Is.LessThan(loserIndex));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var team in createdTeams)
            {
                DeleteRows("/MatchResult", team);
                DeleteRows("/Team", team);
            }
            driver.Quit();
            driver.Dispose();
        }

        private string NewNickname()
        {
            return "p" + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        private void SubmitTeamForm(string name)
        {
            driver.Navigate().GoToUrl($"{HomeUrl}/Team");
            driver.FindElement(By.CssSelector(".add-button")).Click();
            driver.FindElement(By.Id("Name")).SendKeys(name);
            driver.FindElement(By.CssSelector("#createTeamForm .submit-button")).Click();
            wait.Until(d => !d.FindElement(By.Id("createTeamForm")).Displayed);
        }

        private string CreateTeam()
        {
            var name = "ui" + DateTime.Now.Ticks;
            createdTeams.Add(name);
            SubmitTeamForm(name);
            wait.Until(d => d.FindElement(By.XPath($"//tr[td='{name}']")));
            return name;
        }

        private void OpenTeam(string team)
        {
            driver.Navigate().GoToUrl($"{HomeUrl}/Team");
            driver.FindElement(By.XPath($"//tr[td='{team}']//a[contains(@href,'/Details/')]")).Click();
            wait.Until(d => d.FindElement(By.CssSelector(".header h2")).Text.Contains(team));
        }

        private void AddPlayer(string nickname, string age)
        {
            driver.FindElement(By.Id("Nickname")).SendKeys(nickname);
            driver.FindElement(By.Id("Age")).SendKeys(age);
            driver.FindElement(By.Id("addPlayerButton")).Click();
            wait.Until(d => d.FindElement(By.Id("Nickname")).GetAttribute("value") == "");
        }

        private void FillRoster(string team)
        {
            OpenTeam(team);
            for (int i = 0; i < 3; i++)
            {
                AddPlayer(NewNickname(), "20");
            }
        }

        private void TransferPlayer(string nickname, string targetTeam)
        {
            var row = driver.FindElement(By.XPath($"//tr[td='{nickname}']"));
            var dropdown = new SelectElement(row.FindElement(By.Name("newTeamId")));
            dropdown.SelectByText(targetTeam);
            row.FindElement(By.CssSelector(".transfer-button")).Click();
        }

        private void CreateMatch(string teamOne, string teamTwo, string scoreOne, string scoreTwo)
        {
            driver.Navigate().GoToUrl($"{HomeUrl}/MatchResult");
            driver.FindElement(By.CssSelector(".add-button")).Click();
            new SelectElement(driver.FindElement(By.Id("TeamOneId"))).SelectByText(teamOne);
            new SelectElement(driver.FindElement(By.Id("TeamTwoId"))).SelectByText(teamTwo);

            var firstScore = driver.FindElement(By.Id("TeamOneScore"));
            firstScore.Clear();
            firstScore.SendKeys(scoreOne);
            var secondScore = driver.FindElement(By.Id("TeamTwoScore"));
            secondScore.Clear();
            secondScore.SendKeys(scoreTwo);

            var date = driver.FindElement(By.Id("PlayedAt"));
            driver.ExecuteScript("arguments[0].value = '2025-03-01T18:00';", date);

            driver.FindElement(By.CssSelector("#createMatchForm .submit-button")).Click();
            wait.Until(d => !d.FindElement(By.Id("createMatchForm")).Displayed);
        }

        private void DeleteRows(string page, string team)
        {
            driver.Navigate().GoToUrl($"{HomeUrl}{page}");
            var buttons = By.XPath($"//tr[td='{team}']//button[@class='delete-button']");
            var count = driver.FindElements(buttons).Count;

            while (count > 0)
            {
                driver.FindElements(buttons)[0].Click();
                wait.Until(d => d.SwitchTo().Alert()).Accept();
                count--;
                wait.Until(d => d.FindElements(buttons).Count == count);
            }
        }
    }
}