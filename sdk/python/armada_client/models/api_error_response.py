from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.api_error_category import ApiErrorCategory
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.api_error_data import ApiErrorData


T = TypeVar("T", bound="ApiErrorResponse")

_WIRE_NAMES = camel_names(
    "Error",
    "StatusCode",
    "Description",
    "Message",
    "Data",
)


@_attrs_define
class ApiErrorResponse:
    """The body of every REST error.

    Attributes:
        error (ApiErrorCategory): What kind of error it is. It always agrees with the HTTP status.
        status_code (int): The HTTP status.
        description (str): Standard description of Error.
        message (None | str | Unset): Detail for a person. Not stable: do not parse it.
        data (ApiErrorData | None | Unset):
    """

    error: ApiErrorCategory
    status_code: int
    description: str
    message: None | str | Unset = UNSET
    data: ApiErrorData | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.api_error_data import ApiErrorData  # noqa: PLC0415

        error = self.error.value

        status_code = self.status_code

        description = self.description

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        data: dict[str, Any] | None | Unset
        if isinstance(self.data, Unset):
            data = UNSET
        elif isinstance(self.data, ApiErrorData):
            data = self.data.to_dict()
        else:
            data = self.data

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Error": error,
                "StatusCode": status_code,
                "Description": description,
            }
        )
        if message is not UNSET:
            field_dict["Message"] = message
        if data is not UNSET:
            field_dict["Data"] = data

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.api_error_data import ApiErrorData  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        error = ApiErrorCategory(d.pop("Error"))

        status_code = d.pop("StatusCode")

        description = d.pop("Description")

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_data(data: object) -> ApiErrorData | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                data_type_0 = ApiErrorData.from_dict(data)

                return data_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ApiErrorData | None | Unset, data)

        data = _parse_data(d.pop("Data", UNSET))

        api_error_response = cls(
            error=error,
            status_code=status_code,
            description=description,
            message=message,
            data=data,
        )

        api_error_response.additional_properties = d
        return api_error_response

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
