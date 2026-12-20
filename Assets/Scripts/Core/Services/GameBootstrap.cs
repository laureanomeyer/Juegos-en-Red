using UnityEngine;

public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterServices()
    {
        ServiceLocator.Register<ISaveService>(new SaveService());
        ServiceLocator.Register<ILocalizationService>(new UnityLocalizationService());
        ServiceLocator.Register<IConfigService>(new RemoteConfigAdapter());
        ServiceLocator.Register<IPokemonService>(PokemonService.Instance);

        Debug.Log("[Bootstrap] Servicios registrados: Save, Localization, Config, Pokemon.");
    }
}
