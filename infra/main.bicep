
@description('Name prefix for resources')
param name string = 'supportagent'

@description('Location for resources')
param location string = resourceGroup().location

resource storage 'Microsoft.Storage/storageAccounts@2023-01-01' = {
  name: '${name}sa'
  location: location
  sku: { name: 'Standard_LRS' }
  kind: 'StorageV2'
}

output storageConnection string = 'DefaultEndpointsProtocol=https;AccountName=${storage.name};EndpointSuffix=${environment().suffixes.storage}'
