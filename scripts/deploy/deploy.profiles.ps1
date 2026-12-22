@{
    Test = @{
        RepoRoot = ""

        ImageName = "sistemas-aportes"
        ImageTag  = "latest"
        TarFile   = "sistemas-aportes.tar"

        SshUser = "aldos"
        SshHost = "192.168.20.122"

        RemoteDir = "/home/aldos/aportes"

        ComposeService = "sistemas-aportes"
        ContainerName  = "sistemas-aportes"
        AppUrl         = "http://192.168.20.122:8290/Aportes/"
        HealthUrl      = "http://192.168.20.122:8290/health"
    }

    Prod = @{
        RepoRoot = ""

        ImageName = "sistemas-aportes"
        ImageTag  = "latest"
        TarFile   = "sistemas-aportes.tar"

        SshUser = "aldos"
        SshHost = "192.168.20.110"

        RemoteDir = "/home/aldos/aportes"

        ComposeService = "sistemas-aportes"
        ContainerName  = "sistemas-aportes"
        AppUrl         = "http://192.168.20.110:8290/Aportes/"
        HealthUrl      = "http://192.168.20.110:8290/health"
        PublicUrl      = "https://app.sanidad.org.ar/Aportes/"
    }
}
