from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.deployment_verification_definition_input_headers import DeploymentVerificationDefinitionInputHeaders


T = TypeVar("T", bound="DeploymentVerificationDefinitionInput")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Method",
    "Path",
    "RequestBody",
    "Headers",
    "ExpectedStatusCode",
    "MustContainText",
    "Active",
)


@_attrs_define
class DeploymentVerificationDefinitionInput:
    """
    Attributes:
        id (str | Unset):
        name (str | Unset):
        method (str | Unset):
        path (str | Unset):
        request_body (None | str | Unset):
        headers (DeploymentVerificationDefinitionInputHeaders | Unset):
        expected_status_code (int | None | Unset):
        must_contain_text (None | str | Unset):
        active (bool | Unset):
    """

    id: str | Unset = UNSET
    name: str | Unset = UNSET
    method: str | Unset = UNSET
    path: str | Unset = UNSET
    request_body: None | str | Unset = UNSET
    headers: DeploymentVerificationDefinitionInputHeaders | Unset = UNSET
    expected_status_code: int | None | Unset = UNSET
    must_contain_text: None | str | Unset = UNSET
    active: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        method = self.method

        path = self.path

        request_body: None | str | Unset
        if isinstance(self.request_body, Unset):
            request_body = UNSET
        else:
            request_body = self.request_body

        headers: dict[str, Any] | Unset = UNSET
        if not isinstance(self.headers, Unset):
            headers = self.headers.to_dict()

        expected_status_code: int | None | Unset
        if isinstance(self.expected_status_code, Unset):
            expected_status_code = UNSET
        else:
            expected_status_code = self.expected_status_code

        must_contain_text: None | str | Unset
        if isinstance(self.must_contain_text, Unset):
            must_contain_text = UNSET
        else:
            must_contain_text = self.must_contain_text

        active = self.active

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if name is not UNSET:
            field_dict["Name"] = name
        if method is not UNSET:
            field_dict["Method"] = method
        if path is not UNSET:
            field_dict["Path"] = path
        if request_body is not UNSET:
            field_dict["RequestBody"] = request_body
        if headers is not UNSET:
            field_dict["Headers"] = headers
        if expected_status_code is not UNSET:
            field_dict["ExpectedStatusCode"] = expected_status_code
        if must_contain_text is not UNSET:
            field_dict["MustContainText"] = must_contain_text
        if active is not UNSET:
            field_dict["Active"] = active

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.deployment_verification_definition_input_headers import (
            DeploymentVerificationDefinitionInputHeaders,  # noqa: PLC0415
        )

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        name = d.pop("Name", UNSET)

        method = d.pop("Method", UNSET)

        path = d.pop("Path", UNSET)

        def _parse_request_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        request_body = _parse_request_body(d.pop("RequestBody", UNSET))

        _headers = d.pop("Headers", UNSET)
        headers: DeploymentVerificationDefinitionInputHeaders | Unset
        if isinstance(_headers, Unset):
            headers = UNSET
        else:
            headers = DeploymentVerificationDefinitionInputHeaders.from_dict(_headers)

        def _parse_expected_status_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        expected_status_code = _parse_expected_status_code(d.pop("ExpectedStatusCode", UNSET))

        def _parse_must_contain_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        must_contain_text = _parse_must_contain_text(d.pop("MustContainText", UNSET))

        active = d.pop("Active", UNSET)

        deployment_verification_definition_input = cls(
            id=id,
            name=name,
            method=method,
            path=path,
            request_body=request_body,
            headers=headers,
            expected_status_code=expected_status_code,
            must_contain_text=must_contain_text,
            active=active,
        )

        deployment_verification_definition_input.additional_properties = d
        return deployment_verification_definition_input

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
