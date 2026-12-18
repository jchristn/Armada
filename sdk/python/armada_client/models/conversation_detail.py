from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.conversation import Conversation
    from ..models.conversation_turn_progress import ConversationTurnProgress
    from ..models.queued_message import QueuedMessage


T = TypeVar("T", bound="ConversationDetail")

_WIRE_NAMES = camel_names(
    "Conversation",
    "TrackedWorkCount",
    "PendingProposalCount",
    "PendingCliPermissionCount",
    "Queue",
    "ActiveTurn",
)


@_attrs_define
class ConversationDetail:
    """
    Attributes:
        conversation (Conversation):
        tracked_work_count (int):
        pending_proposal_count (int):
        pending_cli_permission_count (int):
        queue (list[QueuedMessage]):
        active_turn (ConversationTurnProgress | None | Unset):
    """

    conversation: Conversation
    tracked_work_count: int
    pending_proposal_count: int
    pending_cli_permission_count: int
    queue: list[QueuedMessage]
    active_turn: ConversationTurnProgress | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.conversation_turn_progress import ConversationTurnProgress  # noqa: PLC0415

        conversation = self.conversation.to_dict()

        tracked_work_count = self.tracked_work_count

        pending_proposal_count = self.pending_proposal_count

        pending_cli_permission_count = self.pending_cli_permission_count

        queue = []
        for queue_item_data in self.queue:
            queue_item = queue_item_data.to_dict()
            queue.append(queue_item)

        active_turn: dict[str, Any] | None | Unset
        if isinstance(self.active_turn, Unset):
            active_turn = UNSET
        elif isinstance(self.active_turn, ConversationTurnProgress):
            active_turn = self.active_turn.to_dict()
        else:
            active_turn = self.active_turn

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Conversation": conversation,
                "TrackedWorkCount": tracked_work_count,
                "PendingProposalCount": pending_proposal_count,
                "PendingCliPermissionCount": pending_cli_permission_count,
                "Queue": queue,
            }
        )
        if active_turn is not UNSET:
            field_dict["ActiveTurn"] = active_turn

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.conversation import Conversation  # noqa: PLC0415
        from ..models.conversation_turn_progress import ConversationTurnProgress  # noqa: PLC0415
        from ..models.queued_message import QueuedMessage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        conversation = Conversation.from_dict(d.pop("Conversation"))

        tracked_work_count = d.pop("TrackedWorkCount")

        pending_proposal_count = d.pop("PendingProposalCount")

        pending_cli_permission_count = d.pop("PendingCliPermissionCount")

        queue = []
        _queue = d.pop("Queue")
        for queue_item_data in _queue:
            queue_item = QueuedMessage.from_dict(queue_item_data)

            queue.append(queue_item)

        def _parse_active_turn(data: object) -> ConversationTurnProgress | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                active_turn_type_0 = ConversationTurnProgress.from_dict(data)

                return active_turn_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ConversationTurnProgress | None | Unset, data)

        active_turn = _parse_active_turn(d.pop("ActiveTurn", UNSET))

        conversation_detail = cls(
            conversation=conversation,
            tracked_work_count=tracked_work_count,
            pending_proposal_count=pending_proposal_count,
            pending_cli_permission_count=pending_cli_permission_count,
            queue=queue,
            active_turn=active_turn,
        )

        conversation_detail.additional_properties = d
        return conversation_detail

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
