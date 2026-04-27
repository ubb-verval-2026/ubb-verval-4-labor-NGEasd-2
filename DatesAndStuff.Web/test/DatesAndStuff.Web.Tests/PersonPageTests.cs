using System;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using SeleniumExtras.WaitHelpers;

namespace DatesAndStuff.Web.Tests;

[TestFixture]
public class PersonPageTests
{
    private IWebDriver driver;
    private StringBuilder verificationErrors;
    private const string BaseURL = "http://localhost:5091";
    private bool acceptNextAlert = true;

    private Process? _blazorProcess;

    [OneTimeSetUp]
    public void StartBlazorServer()
    {
        var webProjectPath = Path.GetFullPath(Path.Combine(
            Assembly.GetExecutingAssembly().Location,
            "../../../../../../src/DatesAndStuff.Web/DatesAndStuff.Web.csproj"
            ));

        var webProjFolderPath = Path.GetDirectoryName(webProjectPath);

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            //Arguments = $"run --project \"{webProjectPath}\"",
            Arguments = "dotnet run --no-build",
            WorkingDirectory = webProjFolderPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        _blazorProcess = Process.Start(startInfo);

        // Wait for the app to become available
        var client = new HttpClient();
        var timeout = TimeSpan.FromSeconds(30);
        var start = DateTime.Now;

        while (DateTime.Now - start < timeout)
        {
            try
            {
                var result = client.GetAsync(BaseURL).Result;
                if (result.IsSuccessStatusCode)
                {
                    break;
                }
            }
            catch (Exception e)
            {
                Thread.Sleep(1000);
            }
        }
    }

    [OneTimeTearDown]
    public void StopBlazorServer()
    {
        if (_blazorProcess != null && !_blazorProcess.HasExited)
        {
            _blazorProcess.Kill(true);
            _blazorProcess.Dispose();
        }
    }

    [SetUp]
    public void SetupTest()
    {
        driver = new ChromeDriver();
        verificationErrors = new StringBuilder();
    }

    [TearDown]
    public void TeardownTest()
    {
        try
        {
            driver.Quit();
            driver.Dispose();
        }
        catch (Exception)
        {
            // Ignore errors if unable to close the browser
        }
        Assert.That(verificationErrors.ToString(), Is.EqualTo(""));
    }

    [TestCase(0)]
    [TestCase(5)]
    [TestCase(-5)]
    [TestCase(10)]
    [TestCase(-10)]
    [TestCase(19)]
    [TestCase(-3)]
    public void Person_SalaryIncrease_ShouldIncrease(int percentage)
    {
        // Arrange
        driver.Navigate().GoToUrl(BaseURL);
        driver.FindElement(By.XPath("//*[@data-test='PersonPageNavigation']")).Click();

        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(5));

        var input = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='SalaryIncreasePercentageInput']")));
        input.Clear();
        input.SendKeys(percentage.ToString());

        // Act
        var submitButton = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='SalaryIncreaseSubmitButton']")));
        submitButton.Click();

        // Assert
        var salaryLabel = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='DisplayedSalary']")));
        var salaryAfterSubmission = double.Parse(salaryLabel.Text);

        var expectedResult = 5000 * (100 + percentage) / 100;
        salaryAfterSubmission.Should().BeApproximately(expectedResult, 0.001);
    }

    [TestCase(-11)]
    [TestCase(-13)]
    [TestCase(-15)]
    [TestCase(-20)]
    [TestCase(-19)]
    [TestCase(-31)]
    public void Person_SalaryDecreaseUnderTen_ShouldResultErrorMessages(int percentage)
    {
        // Arrange
        driver.Navigate().GoToUrl(BaseURL);
        driver.FindElement(By.XPath("//*[@data-test='PersonPageNavigation']")).Click();

        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(5));

        var input = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='SalaryIncreasePercentageInput']")));
        input.Clear();
        input.SendKeys(percentage.ToString());

        // Act
        var submitButton = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='SalaryIncreaseSubmitButton']")));
        submitButton.Click();

        // Assert
        /*
        var salaryLabel = wait.Until(ExpectedConditions.ElementExists(By.XPath("//*[@data-test='DisplayedSalary']")));
        var salaryAfterSubmission = double.Parse(salaryLabel.Text);

        var expectedResult = 5000 * (100 + percentage) / 100;
        salaryAfterSubmission.Should().BeApproximately(expectedResult, 0.001);
        */

        var topErrorElement = wait.Until(ExpectedConditions.ElementExists(By.XPath("//ul[@class='validation-errors']/li[@class='validation-message']")));
        var topErrorText = topErrorElement.Text;

        var fieldErrorElement = wait.Until(ExpectedConditions.ElementExists(By.XPath("//div[@class='validation-message']")));
        var fieldErrorText = fieldErrorElement.Text;

        var expectedErrorMessage = "The specified percentag should be between -10 and infinity.";
        topErrorText.Should().Be(expectedErrorMessage);
        fieldErrorText.Should().Be(expectedErrorMessage);
    }

    [Test]
    public void ExternalBlazePage_FlightsFromMexicoCityToDublin_ShouldBeAtLeastThree()
    {
        driver.Navigate().GoToUrl("https://blazedemo.com");
        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(5));

        var fromDropdown = wait.Until(ExpectedConditions.ElementToBeClickable(By.Name("fromPort")));
        fromDropdown.Click();
        var mexicoOption = wait.Until(ExpectedConditions.ElementToBeClickable(By.XPath("//select[@name='fromPort']/option[text()='Mexico City']")));
        mexicoOption.Click();

        var toDropdown = wait.Until(ExpectedConditions.ElementToBeClickable(By.Name("toPort")));
        toDropdown.Click();
        var dublinOption = wait.Until(ExpectedConditions.ElementToBeClickable(By.XPath("//select[@name='toPort']/option[text()='Dublin']")));
        dublinOption.Click();

        var findFlightsButton = driver.FindElement(By.CssSelector("input[type='submit']"));
        findFlightsButton.Click();

        wait.Until(ExpectedConditions.ElementExists(By.XPath("//table/tbody/tr")));
        var flightRows = driver.FindElements(By.XPath("//table/tbody/tr"));

        flightRows.Count.Should().BeGreaterThanOrEqualTo(3);
    }

    private bool IsElementPresent(By by)
    {
        try
        {
            driver.FindElement(by);
            return true;
        }
        catch (NoSuchElementException)
        {
            return false;
        }
    }

    private bool IsAlertPresent()
    {
        try
        {
            driver.SwitchTo().Alert();
            return true;
        }
        catch (NoAlertPresentException)
        {
            return false;
        }
    }

    private string CloseAlertAndGetItsText()
    {
        try
        {
            IAlert alert = driver.SwitchTo().Alert();
            string alertText = alert.Text;
            if (acceptNextAlert)
            {
                alert.Accept();
            }
            else
            {
                alert.Dismiss();
            }
            return alertText;
        }
        finally
        {
            acceptNextAlert = true;
        }
    }
}