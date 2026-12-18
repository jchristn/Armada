from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.notification_endpoint import NotificationEndpoint


T = TypeVar("T", bound="NotificationEndpointWriteResult")

_WIRE_NAMES = camel_names(
    "Endpoint",
    "SigningSecret",
)


@_attrs_define
class NotificationEndpointWriteResult:
    """
    Attributes:
        endpoint (NotificationEndpoint):
        signing_secret (None | str | Unset):
    """

    endpoint: NotificationEndpoint
    signing_secret: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        endpoint = self.endpoint.to_dict()

        signing_secret: None | str | Unset
        if isinstance(self.signing_secret, Unset):
            signing_secret = UNSET
        else:
            signing_secret = self.signing_secret

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Endpoint": endpoint,
            }
        )
        if signing_secret is not UNSET:
            field_dict["SigningSecret"] = signing_secret

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.notification_endpoint import NotificationEndpoint  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        endpoint = NotificationEndpoint.from_dict(d.pop("Endpoint"))

        def _parse_signing_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        signing_secret = _parse_signing_secret(d.pop("SigningSecret", UNSET))

        notification_endpoint_write_result = cls(
            endpoint=endpoint,
            signing_secret=signing_secret,
        )

        notification_endpoint_write_result.additional_properties = d
        return notification_endpoint_write_result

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
