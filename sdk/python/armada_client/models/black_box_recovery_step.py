from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_action import BlackBoxAction


T = TypeVar("T", bound="BlackBoxRecoveryStep")

_WIRE_NAMES = camel_names(
    "Order",
    "Description",
    "DataLossRisk",
    "McpCommand",
    "RestCommand",
    "CliCommand",
    "Action",
)


@_attrs_define
class BlackBoxRecoveryStep:
    """
    Attributes:
        order (int):
        description (str):
        data_loss_risk (bool):
        mcp_command (None | str | Unset):
        rest_command (None | str | Unset):
        cli_command (None | str | Unset):
        action (BlackBoxAction | None | Unset):
    """

    order: int
    description: str
    data_loss_risk: bool
    mcp_command: None | str | Unset = UNSET
    rest_command: None | str | Unset = UNSET
    cli_command: None | str | Unset = UNSET
    action: BlackBoxAction | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_action import BlackBoxAction  # noqa: PLC0415

        order = self.order

        description = self.description

        data_loss_risk = self.data_loss_risk

        mcp_command: None | str | Unset
        if isinstance(self.mcp_command, Unset):
            mcp_command = UNSET
        else:
            mcp_command = self.mcp_command

        rest_command: None | str | Unset
        if isinstance(self.rest_command, Unset):
            rest_command = UNSET
        else:
            rest_command = self.rest_command

        cli_command: None | str | Unset
        if isinstance(self.cli_command, Unset):
            cli_command = UNSET
        else:
            cli_command = self.cli_command

        action: dict[str, Any] | None | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        elif isinstance(self.action, BlackBoxAction):
            action = self.action.to_dict()
        else:
            action = self.action

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Order": order,
                "Description": description,
                "DataLossRisk": data_loss_risk,
            }
        )
        if mcp_command is not UNSET:
            field_dict["McpCommand"] = mcp_command
        if rest_command is not UNSET:
            field_dict["RestCommand"] = rest_command
        if cli_command is not UNSET:
            field_dict["CliCommand"] = cli_command
        if action is not UNSET:
            field_dict["Action"] = action

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_action import BlackBoxAction  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        order = d.pop("Order")

        description = d.pop("Description")

        data_loss_risk = d.pop("DataLossRisk")

        def _parse_mcp_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mcp_command = _parse_mcp_command(d.pop("McpCommand", UNSET))

        def _parse_rest_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rest_command = _parse_rest_command(d.pop("RestCommand", UNSET))

        def _parse_cli_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cli_command = _parse_cli_command(d.pop("CliCommand", UNSET))

        def _parse_action(data: object) -> BlackBoxAction | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                action_type_0 = BlackBoxAction.from_dict(data)

                return action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxAction | None | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        black_box_recovery_step = cls(
            order=order,
            description=description,
            data_loss_risk=data_loss_risk,
            mcp_command=mcp_command,
            rest_command=rest_command,
            cli_command=cli_command,
            action=action,
        )

        black_box_recovery_step.additional_properties = d
        return black_box_recovery_step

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
