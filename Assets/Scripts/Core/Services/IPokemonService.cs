using System;

public interface IPokemonService
{
    void Get(int pokemonId, Action<PokemonData> onDone);
}
