using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Pages;

namespace SharedBook.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Les écrans qui s'ouvrent par-dessus les onglets, avec un retour arrière.
        Routing.RegisterRoute(Routes.Book, typeof(BookPage));
        Routing.RegisterRoute(Routes.Revelation, typeof(RevelationPage));
        Routing.RegisterRoute(Routes.React, typeof(ReactPage));
        Routing.RegisterRoute(Routes.AddBook, typeof(AddBookPage));
    }
}
