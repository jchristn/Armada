from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxS3SettingsInput")

_WIRE_NAMES = camel_names(
    "Endpoint",
    "Region",
    "Bucket",
    "AccessKey",
    "AccessKeySecret",
    "SecretKey",
    "SecretKeySecret",
    "UsePathStyle",
    "UseSsl",
)


@_attrs_define
class BlackBoxS3SettingsInput:
    """
    Attributes:
        endpoint (None | str | Unset):
        region (None | str | Unset):
        bucket (None | str | Unset):
        access_key (None | str | Unset):
        access_key_secret (None | str | Unset):
        secret_key (None | str | Unset):
        secret_key_secret (None | str | Unset):
        use_path_style (bool | Unset):
        use_ssl (bool | Unset):
    """

    endpoint: None | str | Unset = UNSET
    region: None | str | Unset = UNSET
    bucket: None | str | Unset = UNSET
    access_key: None | str | Unset = UNSET
    access_key_secret: None | str | Unset = UNSET
    secret_key: None | str | Unset = UNSET
    secret_key_secret: None | str | Unset = UNSET
    use_path_style: bool | Unset = UNSET
    use_ssl: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        endpoint: None | str | Unset
        if isinstance(self.endpoint, Unset):
            endpoint = UNSET
        else:
            endpoint = self.endpoint

        region: None | str | Unset
        if isinstance(self.region, Unset):
            region = UNSET
        else:
            region = self.region

        bucket: None | str | Unset
        if isinstance(self.bucket, Unset):
            bucket = UNSET
        else:
            bucket = self.bucket

        access_key: None | str | Unset
        if isinstance(self.access_key, Unset):
            access_key = UNSET
        else:
            access_key = self.access_key

        access_key_secret: None | str | Unset
        if isinstance(self.access_key_secret, Unset):
            access_key_secret = UNSET
        else:
            access_key_secret = self.access_key_secret

        secret_key: None | str | Unset
        if isinstance(self.secret_key, Unset):
            secret_key = UNSET
        else:
            secret_key = self.secret_key

        secret_key_secret: None | str | Unset
        if isinstance(self.secret_key_secret, Unset):
            secret_key_secret = UNSET
        else:
            secret_key_secret = self.secret_key_secret

        use_path_style = self.use_path_style

        use_ssl = self.use_ssl

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if endpoint is not UNSET:
            field_dict["Endpoint"] = endpoint
        if region is not UNSET:
            field_dict["Region"] = region
        if bucket is not UNSET:
            field_dict["Bucket"] = bucket
        if access_key is not UNSET:
            field_dict["AccessKey"] = access_key
        if access_key_secret is not UNSET:
            field_dict["AccessKeySecret"] = access_key_secret
        if secret_key is not UNSET:
            field_dict["SecretKey"] = secret_key
        if secret_key_secret is not UNSET:
            field_dict["SecretKeySecret"] = secret_key_secret
        if use_path_style is not UNSET:
            field_dict["UsePathStyle"] = use_path_style
        if use_ssl is not UNSET:
            field_dict["UseSsl"] = use_ssl

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_endpoint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        endpoint = _parse_endpoint(d.pop("Endpoint", UNSET))

        def _parse_region(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        region = _parse_region(d.pop("Region", UNSET))

        def _parse_bucket(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        bucket = _parse_bucket(d.pop("Bucket", UNSET))

        def _parse_access_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        access_key = _parse_access_key(d.pop("AccessKey", UNSET))

        def _parse_access_key_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        access_key_secret = _parse_access_key_secret(d.pop("AccessKeySecret", UNSET))

        def _parse_secret_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_key = _parse_secret_key(d.pop("SecretKey", UNSET))

        def _parse_secret_key_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_key_secret = _parse_secret_key_secret(d.pop("SecretKeySecret", UNSET))

        use_path_style = d.pop("UsePathStyle", UNSET)

        use_ssl = d.pop("UseSsl", UNSET)

        black_box_s3_settings_input = cls(
            endpoint=endpoint,
            region=region,
            bucket=bucket,
            access_key=access_key,
            access_key_secret=access_key_secret,
            secret_key=secret_key,
            secret_key_secret=secret_key_secret,
            use_path_style=use_path_style,
            use_ssl=use_ssl,
        )

        black_box_s3_settings_input.additional_properties = d
        return black_box_s3_settings_input

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
