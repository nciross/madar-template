using '../main.bicep'

param appName = 'madar-app-resource'
param environment = 'madar-target-env'

// The version that runs. Changing this line deploys it.
param imageTag = '0.1.1'
