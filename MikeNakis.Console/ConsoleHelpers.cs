namespace MikeNakis.Console;

using MikeNakis.Kit;
using static MikeNakis.Kit.GlobalStatics;
using Sys = System;
using SysDiag = System.Diagnostics;

#pragma warning disable RS0030 //banned symbols

public static class ConsoleHelpers
{
	public static void Run( Sys.Func<int> mainFunction )
	{
		registerAppDomainHandlers();

		int exitCode = invokeSafe( () =>
		{
			setConsoleEncoding();
			int result = mainFunction.Invoke();
			//DotNetHelpers.PerformGarbageCollectionAndWait();
			return result;
		} );

		Sys.Environment.Exit( exitCode );
		throw new Sys.InvalidOperationException();

		static int invokeSafe( Sys.Func<int> function )
		{
			if( SysDiag.Debugger.IsAttached )
			{
				return function.Invoke();
			}
			else
			{
				try
				{
					return function.Invoke();
				}
				catch( ApplicationException exception )
				{
					Sys.Console.Error.WriteLine( $"ERROR: {exception.Message}" );
					if( exception.InnerException != null )
						Sys.Console.Error.WriteLine( KitHelpers.BuildShortExceptionMessage( $"    due to", exception.InnerException ) );
					return -1;
				}
				catch( Sys.Exception exception )
				{
					Sys.Console.Error.WriteLine( KitHelpers.BuildShortExceptionMessage( $"ERROR: unhandled exception", exception ) );
					if( SysDiag.Debugger.IsAttached )
						throw;
					return -1;
				}
			}
		}

		static void setConsoleEncoding()
		{
			// PEARL: A wrong choice of project output type can cause mysterious console-related failures.
			//        If the "OutputType" property in the project file is set to "Exe", then the console works fine.
			//        If the "OutputType" property in the project file is mistakenly set to "WinExe", then the console
			//        works mostly fine, EXCEPT THAT trying to set the OutputEncoding of the console blows up
			//        with an exception saying something retarded like "the handle is invalid".
			//        To avoid this, check whether the name of the type implementing System.Console.In is "NullStreamReader".
			Assert( Sys.Console.In.GetType().Name != "NullStreamReader" );
			Sys.Console.OutputEncoding = DotNetHelpers.BomlessUtf8;
			Sys.Console.InputEncoding = DotNetHelpers.BomlessUtf8;
		}
	}

	static void registerAppDomainHandlers()
	{
		//Sys.AppDomain.CurrentDomain.FirstChanceException += firstChanceExceptionHandler;
		Sys.AppDomain.CurrentDomain.ProcessExit += processExitHandler;
		Sys.AppDomain.CurrentDomain.UnhandledException += unhandledExceptionHandler;
	}

	//static void firstChanceExceptionHandler( object? sender, FirstChanceExceptionEventArgs e )
	//{
	//	if( e.Exception.Source == "WindowsBase" )
	//		return;
	//	if( e.Exception.Source == "System.IO.Pipes" )
	//		return;
	//	if( e.Exception.Source == "System.Net.Sockets" )
	//		return;
	//	//if( KitHelpers.FailureTesting.Value )
	//	//	return;
	//	SysDiag.Debug.WriteLine( $"First-chance Exception Event in {e.Exception.Source}: {e.Exception.GetType().FullName}: {e.Exception.Message}" );
	//}

	static void processExitHandler( object? sender, Sys.EventArgs e )
	{
		//Assert( sender.ReferenceEquals( Sys.AppDomain.CurrentDomain ) );
		//Assert( e != null ); //e == null );
		SysDiag.Debug.WriteLine( $"Process '{Sys.AppDomain.CurrentDomain.FriendlyName}' exit code: {Sys.Environment.ExitCode}" );
	}

	static void unhandledExceptionHandler( object sender, Sys.UnhandledExceptionEventArgs e )
	{
		//Assert( sender == null );
		string message = e.ExceptionObject is Sys.Exception exception ? $"{exception.Message}" : $"{e.ExceptionObject}";
		SysDiag.Debug.WriteLine( $"AppDomain Unhandled Exception! (terminating={e.IsTerminating}): {e.ExceptionObject.GetType().FullName}: {message}" );
	}
}
