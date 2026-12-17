from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxGoogleCloudSettingsInput")

_WIRE_NAMES = camel_names(
    "ProjectId",
    "Bucket",
    "CredentialsPath",
    "Endpoint",
)


@_attrs_define
class BlackBoxGoogleCloudSettingsInput:
    """
    Attributes:
        project_id (None | str | Unset):
        bucket (None | str | Unset):
        credentials_path (None | str | Unset):
        endpoint (None | str | Unset):
    """

    project_id: None | str | Unset = UNSET
    bucket: None | str | Unset = UNSET
    credentials_path: None | str | Unset = UNSET
    endpoint: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        project_id: None | str | Unset
        if isinstance(self.project_id, Unset):
            project_id = UNSET
        else:
            project_id = self.project_id

        bucket: None | str | Unset
        if isinstance(self.bucket, Unset):
            bucket = UNSET
        else:
            bucket = self.bucket

        credentials_path: None | str | Unset
        if isinstance(self.credentials_path, Unset):
            credentials_path = UNSET
        else:
            credentials_path = self.credentials_path

        endpoint: None | str | Unset
        if isinstance(self.endpoint, Unset):
            endpoint = UNSET
        else:
            endpoint = self.endpoint

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if project_id is not UNSET:
            field_dict["ProjectId"] = project_id
        if bucket is not UNSET:
            field_dict["Bucket"] = bucket
        if credentials_path is not UNSET:
            field_dict["CredentialsPath"] = credentials_path
        if endpoint is not UNSET:
            field_dict["Endpoint"] = endpoint

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_project_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        project_id = _parse_project_id(d.pop("ProjectId", UNSET))

        def _parse_bucket(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        bucket = _parse_bucket(d.pop("Bucket", UNSET))

        def _parse_credentials_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        credentials_path = _parse_credentials_path(d.pop("CredentialsPath", UNSET))

        def _parse_endpoint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        endpoint = _parse_endpoint(d.pop("Endpoint", UNSET))

        black_box_google_cloud_settings_input = cls(
            project_id=project_id,
            bucket=bucket,
            credentials_path=credentials_path,
            endpoint=endpoint,
        )

        black_box_google_cloud_settings_input.additional_properties = d
        return black_box_google_cloud_settings_input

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
