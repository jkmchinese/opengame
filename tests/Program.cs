// Standalone test runner entry point
OpenGame.Tests.DouDizhuTests.Register();
OpenGame.Tests.XiangQiTests.Register();
OpenGame.Tests.DouDizhuGameLoopTests.Register();
OpenGame.Tests.ShengJiTests.Register();
OpenGame.Tests.Week4RegressionTests.Register();
var suite = OpenGame.Tests.ReplayTestRunner.RunAll();
System.Console.Write(suite.Summary());
System.Environment.Exit(suite.Failed > 0 ? 1 : 0);
