namespace SharedBook.Domain.Books;

/// <summary>
/// Une édition d'un livre : poche, grand format, édition scolaire… Chacune a son ISBN.
/// Les éditions d'une même œuvre sont un seul livre dans SharedBook : les chapitres y sont presque toujours les mêmes.
/// </summary>
public sealed record Edition(Isbn Isbn);
