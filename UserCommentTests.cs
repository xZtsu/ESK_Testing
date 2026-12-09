using OpenQA.Selenium;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Support.UI;

namespace ESK_Testing
{
    [TestCaseOrderer("ESK_Testing.PriorityOrderer", "ESK_Testing")]
    public class UserCommentTests
    {
        public static string CreatedComment { get; set; }
        public static string UpdatedComment { get; set; }

        private const string LoginUrl = "http://localhost:5173/login";
        private const string TestUsername = "Test";
        private const string TestPassword = "Test";
        private const int MarkerIndex = 0; ///mitmes marker kaardil valitakse 

        private static readonly By MarkerLocator =
            By.CssSelector("img.leaflet-marker-icon");

        //ootab kuni kommentaar ilmub nimekirja
        private static IWebElement WaitForComment(IWebDriver driver, string text)
        {
            
            Assert.False(string.IsNullOrEmpty(text),
                "Comment text is empty because an earlier ordered test failed.");

            WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10))
            {
                Message = $"Comment '{text}' did not appear in the Comments section."
            };

            return wait.Until(d =>
            {
                var rows = d.FindElements(CommentRow(text));
                return rows.Count > 0 ? rows[0] : null;
            });
        }

        [Fact] 
        [Order(1)] 

        //1create / logib sisse, valib kaardil skatepargi markeri, lisab kommentaari ja kontrollib kas kommentaar ilmub nimekirja
        public void Should_AddComment_AfterSelectingSkateparkMarker()
        {
            //Setup
            IWebDriver driver = new FirefoxDriver();
            LoginAsUser(driver);
            SelectSkateparkMarker(driver);

            //tegevus
            CreatedComment = $"Selenium {Guid.NewGuid():N}"[..20];

            IWebElement input = driver.FindElement(
                By.XPath("//textarea[@placeholder='Write a comment']"));
            input.Clear();
            input.Click();
            input.SendKeys(CreatedComment);

            driver.FindElement(
                By.XPath("//button[normalize-space()='Post comment']")).Click();
            Thread.Sleep(1500);

            //kontroll
            string rowText = WaitForComment(driver, CreatedComment).Text;

            driver.Quit();

            Assert.Contains(CreatedComment, rowText);
        }

        [Fact]
        [Order(2)]
        // test 2 logib sisse, valib sama markeri uuesti ja kontrollib kas test 1 kommentaar on nimekirjas
        public void Should_ShowPreviousComment_AfterReopeningSkateparkMarker()
        {
            //Setup
            IWebDriver driver = new FirefoxDriver();
            LoginAsUser(driver);
            SelectSkateparkMarker(driver);

            //kontroll
            string rowText = WaitForComment(driver, CreatedComment).Text;

            driver.Quit();

            Assert.Contains(CreatedComment, rowText);
        }

        [Fact]
        [Order(3)]
        // update test 3 logib sisse, valib markeri, muudab test 1 kommentaari teksti, salvestab ja kontrollib kas uus tekst ning "(edited)" on olemas
        public void Should_UpdatePreviousComment_WithNewText()
        {
            //setup
            IWebDriver driver = new FirefoxDriver();
            LoginAsUser(driver);
            SelectSkateparkMarker(driver);

            

            //rida võetakse üks kord, sest Vue vahetab muutmise ajal kommentaari sisemised elemendid välja
            IWebElement row = WaitForComment(driver, CreatedComment);
            row.FindElement(By.XPath(".//button[normalize-space()='Edit']")).Click();
            Thread.Sleep(300);

            UpdatedComment = $"Updated {Guid.NewGuid():N}"[..20];

            IWebElement editInput = row.FindElement(By.XPath(".//form//textarea"));
            editInput.Clear();
            editInput.SendKeys(UpdatedComment);

            row.FindElement(By.XPath(".//button[normalize-space()='Save']")).Click();
            Thread.Sleep(1000);

            //kontroll
            string rowText = WaitForComment(driver, UpdatedComment).Text;

            driver.Quit();

            Assert.Contains(UpdatedComment, rowText);
            Assert.Contains("(edited)", rowText);
        }

        [Fact]
        [Order(4)]
        // test 4 delete logib sisse, valib markeri, kustutab uuendatud kommentaari ja kontrollib kas kommentaar on nimekirjast kadunud
        public void Should_DeletePreviousComment_WhenCommentFound()
        {
            bool canAssert = false;
            bool isStillVisible = true;

            //Ülesseade
            IWebDriver driver = new FirefoxDriver();
            LoginAsUser(driver);
            SelectSkateparkMarker(driver);

            IWebElement row = WaitForComment(driver, UpdatedComment);

            if (row.Text.Contains(UpdatedComment))
            {
                canAssert = true;

                //tegevus
                row.FindElement(By.XPath(".//button[normalize-space()='Delete']")).Click();

                //kustutamine küsib kinnitust brauseri aknas
                WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(5));
                IAlert alert = wait.Until(d => d.SwitchTo().Alert());
                Thread.Sleep(500);
                alert.Accept();
                Thread.Sleep(1000);

                //kontroll
                isStillVisible = driver.FindElements(CommentRow(UpdatedComment)).Count > 0;
            }

            driver.Quit();

            Assert.True(canAssert);
            Assert.False(isStillVisible);
        }

        //leiab kommentaari rea "Comments" teksti järgi
        private static By CommentRow(string text) =>
            By.XPath($"//section[h3[normalize-space()='Comments']]//li[contains(normalize-space(), '{text}')]");

        //ootab kuni markerid on kaardil, klikib valitud markerit, ootab kuni kommentaaride sektsioon ilmub
        private static void SelectSkateparkMarker(IWebDriver driver)
        {
            WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));

            IWebElement marker = wait.Until(d =>
            {
                var markers = d.FindElements(MarkerLocator);
                return markers.Count > MarkerIndex ? markers[MarkerIndex] : null;
            });

            //markerid kattuvad üksteisega, seega tavaline klikk tabaks ainult pealmist
            ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", marker);

            wait.Until(d =>
                d.FindElements(By.XPath("//h3[normalize-space()='Comments']")).Count > 0);
        }

        //logib sisse ja liigub Skateparks lehele
        private static void LoginAsUser(IWebDriver driver)
        {
            driver.Url = LoginUrl;
            Thread.Sleep(1000);

            IWebElement userNameInput = driver.FindElement(By.Id("UserName"));
            userNameInput.Clear();
            userNameInput.SendKeys(TestUsername);

            IWebElement passwordInput = driver.FindElement(By.Id("Password"));
            passwordInput.Clear();
            passwordInput.SendKeys(TestPassword);

            driver.FindElement(By.XPath("//button[normalize-space()='Log in']")).Click();
            Thread.Sleep(2000);

            driver.FindElement(By.Id("RL_Skateparks")).Click();
            Thread.Sleep(1500);
        }
    }
}