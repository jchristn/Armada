from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.deployment_verification_definition_headers import DeploymentVerificationDefinitionHeaders


T = TypeVar("T", bound="DeploymentVerificationDefinition")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Method",
    "Path",
    "Headers",
    "Active",
    "RequestBody",
    "ExpectedStatusCode",
    "MustContainText",
)


@_attrs_define
class DeploymentVerificationDefinition:
    """
    Attributes:
        id (str):
        name (str):
        method (str):
        path (str):
        headers (DeploymentVerificationDefinitionHeaders):
        active (bool):
        request_body (None | str | Unset):
        expected_status_code (int | None | Unset):
        must_contain_text (None | str | Unset):
    """

    id: str
    name: str
    method: str
    path: str
    headers: DeploymentVerificationDefinitionHeaders
    active: bool
    request_body: None | str | Unset = UNSET
    expected_status_code: int | None | Unset = UNSET
    must_contain_text: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        name = self.name

        method = self.method

        path = self.path

        headers = self.headers.to_dict()

        active = self.active

        request_body: None | str | Unset
        if isinstance(self.request_body, Unset):
            request_body = UNSET
        else:
            request_body = self.request_body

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Method": method,
                "Path": path,
                "Headers": headers,
                "Active": active,
            }
        )
        if request_body is not UNSET:
            field_dict["RequestBody"] = request_body
        if expected_status_code is not UNSET:
            field_dict["ExpectedStatusCode"] = expected_status_code
        if must_contain_text is not UNSET:
            field_dict["MustContainText"] = must_contain_text

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.deployment_verification_definition_headers import DeploymentVerificationDefinitionHeaders  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        method = d.pop("Method")

        path = d.pop("Path")

        headers = DeploymentVerificationDefinitionHeaders.from_dict(d.pop("Headers"))

        active = d.pop("Active")

        def _parse_request_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        request_body = _parse_request_body(d.pop("RequestBody", UNSET))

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

        deployment_verification_definition = cls(
            id=id,
            name=name,
            method=method,
            path=path,
            headers=headers,
            active=active,
            request_body=request_body,
            expected_status_code=expected_status_code,
            must_contain_text=must_contain_text,
        )

        deployment_verification_definition.additional_properties = d
        return deployment_verification_definition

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
