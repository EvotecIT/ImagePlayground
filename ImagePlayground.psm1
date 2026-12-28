# Get public and private function definition files.
$Public = @( Get-ChildItem -Path $PSScriptRoot\Public\*.ps1 -ErrorAction SilentlyContinue -Recurse -File)
$Private = @( Get-ChildItem -Path $PSScriptRoot\Private\*.ps1 -ErrorAction SilentlyContinue -Recurse -File)
$Classes = @( Get-ChildItem -Path $PSScriptRoot\Classes\*.ps1 -ErrorAction SilentlyContinue -Recurse -File)
$Enums = @( Get-ChildItem -Path $PSScriptRoot\Enums\*.ps1 -ErrorAction SilentlyContinue -Recurse -File)
# Get all assemblies
$AssemblyFolders = @(Get-ChildItem -Path $PSScriptRoot\Lib -Directory -ErrorAction SilentlyContinue)

# to speed up development locally you can opt into source binaries instead of packaged Lib assets
$Development = $env:IMAGEPLAYGROUND_DEVELOPMENT -eq '1'
$DevelopmentPath = "$PSScriptRoot\Sources\ImagePlayground.PowerShell\bin\Debug"
$DevelopmentFolderCore = "net10.0"
$DevelopmentFolderDefault = "net472"
$BinaryModules = @(
    "ImagePlayground.PowerShell.dll"
)

# Lets find which libraries we need to load
$Default = $false
$Core = $false
$Standard = $false
foreach ($A in $AssemblyFolders.Name) {
    if ($A -eq 'Default') {
        $Default = $true
    } elseif ($A -eq 'Core') {
        $Core = $true
    } elseif ($A -eq 'Standard') {
        $Standard = $true
    }
}
if ($Standard -and $Core -and $Default) {
    $FrameworkNet = 'Default'
    $Framework = 'Standard'
} elseif ($Standard -and $Core) {
    $Framework = 'Standard'
    $FrameworkNet = 'Standard'
} elseif ($Core -and $Default) {
    $Framework = 'Core'
    $FrameworkNet = 'Default'
} elseif ($Standard -and $Default) {
    $Framework = 'Standard'
    $FrameworkNet = 'Default'
} elseif ($Standard) {
    $Framework = 'Standard'
    $FrameworkNet = 'Standard'
} elseif ($Core) {
    $Framework = 'Core'
    $FrameworkNet = ''
} elseif ($Default) {
    $Framework = ''
    $FrameworkNet = 'Default'
} else {
    #Write-Error -Message 'No assemblies found'
}

# Ensure native runtime libraries are discoverable on Windows
if ($IsWindows) {
    $arch = [System.Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture
    $archFolder = switch ($arch) {
        'X64' {
            'win-x64'
        }
        'X86' {
            'win-x86'
        }
        'Arm64' {
            'win-arm64'
        }
        'Arm' {
            'win-arm'
        }
        default {
            'win-x64'
        }
    }

    if ($Development) {
        $baseDir = if ($PSEdition -eq 'Core') {
            Join-Path $DevelopmentPath $DevelopmentFolderCore
        } else {
            Join-Path $DevelopmentPath $DevelopmentFolderDefault
        }
    } else {
        $baseDir = if ($PSEdition -eq 'Core' -and $Framework) {
            Join-Path $PSScriptRoot "Lib/$Framework"
        } elseif ($FrameworkNet) {
            Join-Path $PSScriptRoot "Lib/$FrameworkNet"
        } else {
            $null
        }
    }

    if ($baseDir) {
        $runtimePath = Join-Path $baseDir "runtimes/$archFolder/native"
        if (Test-Path $runtimePath) {
            Write-Verbose -Message "Adding $runtimePath to PATH"
            $env:PATH = "$runtimePath;" + $env:PATH
        }
    }
}

$Assembly = @(
    if ($Development) {
        if ($PSEdition -eq 'Core') {
            Get-ChildItem -Path $DevelopmentPath\$DevelopmentFolderCore -Filter '*.dll' -Recurse | Where-Object { 
                $_.FullName -notmatch '[\\/]runtimes[\\/]' -and
                $_.DirectoryName -notmatch '[\\/](x64|x86|arm64|arm|musl-x64)$'
            }
        } else {
            Get-ChildItem -Path $DevelopmentPath\$DevelopmentFolderDefault -Filter '*.dll' -Recurse | Where-Object { 
                $_.FullName -notmatch '[\\/]runtimes[\\/]' -and
                $_.DirectoryName -notmatch '[\\/](x64|x86|arm64|arm|musl-x64)$' -and
                $_.Name -notmatch '^lib(HarfBuzzSharp|SkiaSharp)\.(dll|so|dylib)$'
            }
        }
    } else {
        if ($Framework -and $PSEdition -eq 'Core') {
            Get-ChildItem -Path $PSScriptRoot\Lib\$Framework -Filter '*.dll' -Recurse | Where-Object { 
                $_.FullName -notmatch '[\\/]runtimes[\\/]' -and
                $_.DirectoryName -notmatch '[\\/](x64|x86|arm64|arm|musl-x64)$'
            }
        }
        if ($FrameworkNet -and $PSEdition -ne 'Core') {
            Get-ChildItem -Path $PSScriptRoot\Lib\$FrameworkNet -Filter '*.dll' -Recurse | Where-Object { 
                $_.FullName -notmatch '[\\/]runtimes[\\/]' -and
                $_.DirectoryName -notmatch '[\\/](x64|x86|arm64|arm|musl-x64)$' -and
                $_.Name -notmatch '^lib(HarfBuzzSharp|SkiaSharp)\.(dll|so|dylib)$'
            }
        }
    }
)

$BinaryDev = @(
    if ($Development) {
        foreach ($BinaryModule in $BinaryModules) {
            if ($PSEdition -eq 'Core') {
                $Variable = Resolve-Path "$DevelopmentPath\$DevelopmentFolderCore\$BinaryModule"
            } else {
                $Variable = Resolve-Path "$DevelopmentPath\$DevelopmentFolderDefault\$BinaryModule"
            }
            $Variable
            Write-Verbose "Development mode: Using binaries from $Variable"
        }
    }
)

$FoundErrors = @(
    if ($Development) {
        foreach ($BinaryModule in $BinaryDev) {
            try {
                Write-Verbose -Message "Importing binary module from $BinaryModule"
                Import-Module -Name $BinaryModule -Force -ErrorAction Stop
            } catch {
                Write-Warning "Failed to import module $($BinaryModule): $($_.Exception.Message)"
                $true
            }
        }
    } else {
        foreach ($BinaryModule in $BinaryModules) {
            try {
                if ($Framework -and $PSEdition -eq 'Core') {
                    $BinaryModulePath = "$PSScriptRoot\Lib\$Framework\$BinaryModule"
                    Write-Verbose -Message "Importing binary module from $BinaryModulePath"
                    Import-Module -Name $BinaryModulePath -Force -ErrorAction Stop
                }
                if ($FrameworkNet -and $PSEdition -ne 'Core') {
                    $BinaryModulePath = "$PSScriptRoot\Lib\$FrameworkNet\$BinaryModule"
                    Write-Verbose -Message "Importing binary module from $BinaryModulePath"
                    Import-Module -Name $BinaryModulePath -Force -ErrorAction Stop
                }
            } catch {
                Write-Warning "Failed to import module $($BinaryModule): $($_.Exception.Message)"
                $true
            }
        }
    }
    
    # Get already loaded assemblies to avoid conflicts
    $LoadedAssemblies = [AppDomain]::CurrentDomain.GetAssemblies() | ForEach-Object {
        $_.GetName().Name
    }
    
    foreach ($Import in @($Assembly)) {
        try {
            # Skip if assembly is already loaded (by name, regardless of version)
            $AssemblyName = [System.IO.Path]::GetFileNameWithoutExtension($Import.Name)
            if ($AssemblyName -in $LoadedAssemblies) {
                Write-Verbose -Message "Skipping already loaded assembly: $($Import.Name)"
                continue
            }
            
            Write-Verbose -Message $Import.FullName
            Add-Type -Path $Import.Fullname -ErrorAction Stop
            #  }
        } catch [System.Reflection.ReflectionTypeLoadException] {
            Write-Warning "Processing $($Import.Name) Exception: $($_.Exception.Message)"
            $LoaderExceptions = $($_.Exception.LoaderExceptions) | Sort-Object -Unique
            foreach ($E in $LoaderExceptions) {
                Write-Warning "Processing $($Import.Name) LoaderExceptions: $($E.Message)"
            }
            $true
            #Write-Error -Message "StackTrace: $($_.Exception.StackTrace)"
        } catch {
            Write-Warning "Processing $($Import.Name) Exception: $($_.Exception.Message)"
            $LoaderExceptions = $($_.Exception.LoaderExceptions) | Sort-Object -Unique
            foreach ($E in $LoaderExceptions) {
                Write-Warning "Processing $($Import.Name) LoaderExceptions: $($E.Message)"
            }
            $true
            #Write-Error -Message "StackTrace: $($_.Exception.StackTrace)"
        }
    }
    #Dot source the files
    foreach ($Import in @($Classes + $Enums + $Private + $Public)) {
        try {
            . $Import.Fullname
        } catch {
            Write-Error -Message "Failed to import functions from $($import.Fullname): $_"
            $true
        }
    }
)

if ($FoundErrors.Count -gt 0) {
    $ModuleName = (Get-ChildItem $PSScriptRoot\*.psd1).BaseName
    Write-Warning "Importing module $ModuleName failed. Fix errors before continuing."
    throw "Importing module $ModuleName failed. Fix errors before continuing."
    #break
}

Export-ModuleMember -Function '*' -Alias '*' -Cmdlet '*'

