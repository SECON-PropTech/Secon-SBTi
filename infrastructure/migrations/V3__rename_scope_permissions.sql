DO $$
BEGIN
    -- Stop if a new name already exists as an unrecognized permission.
    IF EXISTS (
        SELECT 1 FROM role_permission
        WHERE permission IN (
            'ReadPurchasedGoodsAndServices',
            'WritePurchasedGoodsAndServices',
            'ReadSoldProductUsage',
            'WriteSoldProductUsage',
            'ReadSoldProductEndOfLife',
            'WriteSoldProductEndOfLife'
        )
    ) THEN
        RAISE EXCEPTION 'The new scope permission names already exist.';
    END IF;

    UPDATE role_permission AS rp
    SET permission = mapping.new_permission
    FROM (
        VALUES
            ('ReadScope31', 'ReadPurchasedGoodsAndServices'),
            ('WriteScope31', 'WritePurchasedGoodsAndServices'),
            ('ReadScope311', 'ReadSoldProductUsage'),
            ('WriteScope311', 'WriteSoldProductUsage'),
            ('ReadScope312', 'ReadSoldProductEndOfLife'),
            ('WriteScope312', 'WriteSoldProductEndOfLife')
    ) AS mapping(old_permission, new_permission)
    WHERE rp.permission = mapping.old_permission;
END;
$$;
