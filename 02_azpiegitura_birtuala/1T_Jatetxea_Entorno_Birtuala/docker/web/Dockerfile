# Dockerfile for Apache + PHP 8.4 Web Frontend (Zero Direct DB Access)
FROM php:8.4-apache

# Enable Apache rewrite module and AllowOverride All so .htaccess blocks .env and internal PHP partials
RUN a2enmod rewrite headers \
    && sed -i 's/AllowOverride None/AllowOverride All/g' /etc/apache2/apache2.conf

# Copy web files
COPY . /var/www/html/

# Permissions
RUN chown -R www-data:www-data /var/www/html

EXPOSE 80

CMD ["apache2-foreground"]
