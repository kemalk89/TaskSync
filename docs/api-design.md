Inspired by https://blog.postman.com/rest-api-best-practices/

- use api versioning
- use nouns, not verbs (HTTP methods already describe the action)
- use plural nouns for collections
```
GET     /api/v1/users               List all users
GET     /api/v1/users/123           Get specific user
POST    /api/v1/users               Create new user
PUT     /api/v1/users/123           Update user
DELETE  /api/v1/users/123           Delete user
```

- For nested collections, avoid going too deep
```
GET     /api/v1/users/123/orders    Get orders for a specific user
GET     /api/v1/orders/456/items    Get items in a specific order
```
